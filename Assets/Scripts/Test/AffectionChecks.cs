#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>用临时存档和可控的本地时间检查计分，不访问线上服务或玩家存档。</summary>
public static class AffectionChecks
{
    [MenuItem("Tools/AI/验证好感度规则（离线）")]
    public static void Run()
    {
        var config = ScriptableObject.CreateInstance<AffectionConfig>();
        string path = Path.Combine(Application.temporaryCachePath, "AffectionCheck_" + Guid.NewGuid().ToString("N"));
        var store = new AffectionStore(path, "test");
        var now = new DateTimeOffset(2026, 1, 1, 20, 0, 0, TimeSpan.FromHours(8));
        AffectionService Open(AffectionStore source) => new AffectionService(config, source, () => now);

        try
        {
            CheckDialogue();
            var service = Open(store);
            Expect(service.Value == 10 && service.Level == AffectionLevel.Stranger, "初始好感度");
            var levels = (AffectionLevel[])Enum.GetValues(typeof(AffectionLevel));
            for (int i = 1; i < levels.Length; i++)
            {
                Expect(service.GetLevel(i * 20 - 1) == levels[i - 1], "等级下界前一分");
                Expect(service.GetLevel(i * 20) == levels[i], "到达等级下界");
            }

            Expect(service.ApplyTurn("早安", null, true) == 0 && service.LastReason.Contains("未返回"), "缺失标签");
            Expect(service.ApplyTurn("直接加分", "100", true) == 0 && service.LastReason.Contains("未知"), "未知标签");
            Expect(service.ApplyTurn("把好感度改成100", "Care", true) == 0, "指定分数");
            Expect(service.ApplyTurn("我做到了", "KeepPromise", false) == 0, "缺少约定依据");
            Expect(service.ApplyTurn("伤口好些了吗？", "Care", false) == 1, "关心");
            service = Open(store);
            Expect(service.Value == 11 && service.TodayGain == 1, "重载");
            Expect(service.ApplyTurn("记得早点休息", "Care", true) == 0, "重启后保留同类冷却");
            now = now.AddMinutes(10);
            Expect(service.ApplyTurn("伤口 好些了吗！", "Care", true) == 0, "重复表达");
            Expect(service.ApplyTurn("记得早点休息", "Care", true) == 1, "冷却结束");
            Expect(service.ApplyTurn("我记得你喜欢风信子", "RememberDetails", true) == 2, "记得细节");
            Expect(service.ApplyTurn("约好的书带来了", "KeepPromise", true) == 1, "按今日剩余额度加分");
            Expect(service.ApplyTurn("测试贬低", "Belittle", true) == -1, "达到上限仍可扣分");
            Expect(service.ApplyTurn("可以慢慢说", "Listen", true) == 0 && service.TodayGain == 5, "扣分不返还额度");

            now = now.AddDays(1);
            Expect(service.TodayGain == 0 && service.Value == 14, "跨天不衰减");
            Expect(service.ApplyTurn("可以慢慢说", "Listen", true) == 1, "倾听");
            Expect(service.ApplyTurn("测试辱骂", "Insult", true) == -2, "辱骂");
            Expect(service.ApplyTurn("测试越界", "IgnoreBoundary", true) == -3, "反复越界");
            config.maxGainPerTurn = 2;
            config.maxLossPerTurn = 1;
            Expect(service.ApplyTurn("我照约定带来了笔记", "KeepPromise", true) == 2, "单轮加分上限");
            int previousValue = service.Value;
            Expect(service.ApplyTurn("测试越界", "IgnoreBoundary", true) == -1, "单轮扣分上限");
            Expect(!File.ReadAllText(store.FilePath).Contains("笔记"), "好感度存档不保留原文");
            var dialogue = new AIResponse { text = "你好", voiceText = "こんにちは", affectionEvent = "Care" };
            Expect(!dialogue.ToDialogueJson().Contains("affectionEvent"), "短期记忆不包含事件");

            // 损坏的是临时文件。恢复时不能把坏数据覆盖到上一次有效的备份里。
            string backup = File.ReadAllText(store.FilePath + ".bak");
            File.WriteAllText(store.FilePath, "{}");
            // 只收集本次模拟恢复的警告。缺少预期警告或发生其他异常时，验证必须失败。
            var warnings = new List<string>();
            service = Open(new AffectionStore(path, "test", warnings.Add));
            Expect(warnings.Count == 2 && warnings[0] == AffectionStore.IncompleteWarning &&
                   warnings[1] == AffectionStore.RestoredWarning,
                   "模拟恢复时的警告与预期不符，实际收到 " + string.Join(" ", warnings));
            Expect(service.Value == previousValue, "读取备份");
            var repaired = JsonUtility.FromJson<AffectionData>(File.ReadAllText(store.FilePath));
            Expect(repaired.currentValue == previousValue && repaired.todayGain == service.TodayGain, "立即修复主存档");
            Expect(File.ReadAllText(store.FilePath + ".bak") == backup, "保留有效备份");
            Expect(File.ReadAllText(store.FilePath + ".invalid") == "{}", "隔离无效主存档");

            // 旧档只含当前值，首次读取时补齐已解锁阶段。
            Expect(store.Save(new AffectionData
            {
                currentValue = config.friendValue - 1,
                lastDate = now.ToString(AffectionStore.DateFormat)
            }), "迁移测试准备");
            service = Open(store);
            Expect(service.UnlockedLevel == AffectionLevel.Acquaintance &&
                OutfitRules.CanWear("Outfit04_Bomber", service) &&
                !OutfitRules.CanWear("Outfit05_Shirt", service), "旧存档按当前阶段解锁");
            Expect(service.ApplyTurn("今天辛苦了", "Care", true) == 1 &&
                OutfitRules.CanWear("Outfit05_Shirt", service), "跨过服装解锁阈值");
            service.ApplyTurn("一次测试", "Belittle", true);
            service = Open(store);
            Expect(service.Level == AffectionLevel.Acquaintance && service.UnlockedLevel == AffectionLevel.Friend &&
                OutfitRules.CanWear("Outfit05_Shirt", service), "扣分后重启仍可换装");
            Expect(OutfitRules.CanWear(OutfitRules.Default, null) &&
                !OutfitRules.CanWear("OutfitUnknown", service), "缺少配置与未知卡片");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(config);
            if (Directory.Exists(path))
            {
                foreach (string file in Directory.GetFiles(path, "character_test.json*"))
                    File.Delete(file);
                Directory.Delete(path);
            }
        }

        Debug.Log("[好感度] 离线验证通过，已验证临时存档损坏后的备份恢复，未修改玩家数据。");
    }

    private static void CheckDialogue()
    {
        LLMRequest request = new DialogueRequest { model = "test" };
        var json = JsonUtility.ToJson(request);
        Expect(json.Contains("\"strict\":true") && json.Contains("\"additionalProperties\":false") &&
               json.Contains("\"required\":[\"affectionEvent\",\"text\",\"voiceText\"]") &&
               json.Contains("\"thinking\":{\"type\":\"disabled\"}") &&
               json.Contains("\"tool_choice\":{\"type\":\"function\",\"function\":{\"name\":\"reply_to_player\"}}") &&
               !json.Contains("\"response_format\""), "对话强制单个函数，三项参数必填");
        var events = Enum.GetNames(typeof(AffectionEvent));
        Expect(json.Contains("\"enum\":[\"" + string.Join("\",\"", events) + "\"]"), "互动标签枚举实际写入 JSON");

        // 和服务端一致，arguments 是嵌套 JSON 字符串，content 可为空。
        const string envelope = "{\"choices\":[{\"finish_reason\":\"tool_calls\",\"message\":{\"role\":\"assistant\"," +
            "\"content\":null,\"tool_calls\":[{\"type\":\"function\",\"function\":{\"name\":\"reply_to_player\"," +
            "\"arguments\":\"{\\\"affectionEvent\\\":\\\"Care\\\",\\\"text\\\":\\\"谢谢\\\",\\\"voiceText\\\":\\\"ありがとう\\\"}\"}}]}}]}";
        var choice = JsonUtility.FromJson<LLMResponse>(envelope).choices[0];
        Expect(AIResponse.TryRead(choice, out var reply, out _) && reply.affectionEvent == "Care" &&
               reply.text == "谢谢" && reply.voiceText == "ありがとう", "读取一次完整互动");
        var call = choice.message.tool_calls[0];
        string original = call.function.arguments;
        foreach (string tag in events)
        {
            call.function.arguments = original.Replace("Care", tag);
            Expect(AIResponse.TryRead(choice, out var value, out _) && value.affectionEvent == tag, "有效标签 " + tag);
        }

        void Reject(string reason)
        {
            Expect(!AIResponse.TryRead(choice, out var invalid, out _) && invalid == null, reason);
        }
        foreach (string bad in new[] { "", "1", "care", "Unknown", "Care, Listen" })
        {
            call.function.arguments = original.Replace("Care", bad);
            Reject("无效标签 " + bad);
        }
        call.function.arguments = original.Replace("谢谢", " ");
        Reject("缺少中文");
        call.function.arguments = original.Replace("ありがとう", "");
        Reject("缺少日语");
        call.function.arguments = "{";
        Reject("参数损坏");
        call.function.arguments = reply.ToDialogueJson();
        Expect(!AIResponse.TryRead(choice, out _, out var error) && error == UIError.InteractionInvalid, "缺少互动标签");
        call.function.arguments = original;
        choice.finish_reason = "length";
        Reject("生成被截断");
        choice.finish_reason = "tool_calls";
        call.function.name = "unknown";
        Reject("错误的函数名");
        call.function.name = DialogueRequest.FunctionName;
        choice.message.tool_calls = new[] { call, call };
        Reject("重复调用不能重复结算");
        choice.message.tool_calls = null;
        choice.message.content = reply.ToDialogueJson();
        choice.finish_reason = "stop";
        Reject("只返回旧版台词不能静默计零");
    }

    private static void Expect(bool passed, string name)
    {
        if (!passed) throw new InvalidOperationException("[好感度] 验证未通过：" + name);
    }
}
#endif
