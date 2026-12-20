#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>临时文件和模拟回复，不访问网络、玩家存档或角色资源。</summary>
public static class DiaryChecks
{
    [MenuItem("Tools/AI/验证日记系统（离线）")]
    public static void Run()
    {
        string directory = Path.Combine(Application.temporaryCachePath, "DiaryCheck_" + Guid.NewGuid().ToString("N"));
        var character = ScriptableObject.CreateInstance<AICharacterConfig>();
        var config = ScriptableObject.CreateInstance<AIConfig>();
        character.characterName = "林舟";
        character.personality = "喜欢观察植物的园艺师";
        config.llmModel = "offline";
        var warnings = new List<string>();
        var requests = new List<DiaryRequest>();
        string reply = "{\"body\":\"我今天看见了一株风信子。\"}";
        var start = new DateTime(2026, 12, 19, 23, 53, 0);
        IEnumerator Write(AIConfig _, DiaryRequest request, Action<string> success)
        {
            requests.Add(request);
            if (reply != null) success(reply);
            yield break;
        }
        DiaryService Open() => new DiaryService(character, new DiaryStore(directory, "test", warnings.Add), Write);
        bool Add(DiaryService d, int i) => d.AddTurn($"问题{i:00}", $"回答{i:00}", "朋友", start.AddMinutes(i));

        try
        {
            var book = Open();
            Expect(book.Entries.Count == 0 && book.PendingTurns == 0, "新日记本");
            Expect(DiaryWriter.ReadBody("不是 JSON") == null && DiaryWriter.ReadBody("{\"text\":\"聊天回复\"}") == null &&
                   DiaryWriter.ReadBody("{\"body\":\"  \"}") == null, "异常回复不能写入日记");
            Expect(!book.AddTurn("问题", " ", null, start) && book.PendingTurns == 0, "无效回复不累计");
            for (int i = 1; i <= 7; i++) Expect(!Add(book, i), "未满八轮不写");
            RunToEnd(book.WritePending(config));
            Expect(requests.Count == 0, "未满八轮不请求模型");
            book = Open();
            Expect(book.PendingTurns == 7 && Add(book, 8), "重启后第八轮触发");
            book = Open();
            Expect(book.ShouldResume, "中断的整批可以恢复");

            var writing = book.WritePending(config);
            Expect(writing.MoveNext() && book.IsWriting, "开始写作");
            RunToEnd(book.WritePending(config));
            Expect(requests.Count == 0, "同一批不能并发写两次");
            Expect(!Add(book, 9), "写作时接收下一轮");
            RunToEnd((IEnumerator)writing.Current);
            RunToEnd(writing);
            Expect(book.Entries.Count == 1 && book.PendingTurns == 1 && !book.IsWriting, "只结算前八轮");
            Expect(book.Entries[0].time == "2026-12-20 00:01", "跨日按第八轮落款");
            string material = requests[0].messages[1].content;
            var json = JsonUtility.ToJson(requests[0]);
            Expect(json.Contains("\"response_format\":{\"type\":\"json_object\"}") &&
                   !json.Contains("\"tools\"") && !json.Contains("\"tool_choice\""), "日记保持原 JSON 协议");
            Expect(material.Contains("问题01") && material.Contains("回答08") && !material.Contains("问题09"), "第一批素材范围");
            Expect(requests[0].messages.Count == 2 && requests[0].messages[0].content.Contains("林舟") &&
                   requests[0].messages[0].content.Contains("朋友"), "角色和关系阶段");
            Expect(!File.ReadAllText(book.SavePath).Contains("问题01") &&
                   !File.ReadAllText(book.SavePath + ".bak").Contains("问题01"), "移除已写完的素材");

            for (int i = 10; i <= 16; i++) Expect(Add(book, i) == (i == 16), "第十六轮再写一篇");
            reply = null;
            RunToEnd(book.WritePending(config));
            book = Open();
            Expect(book.Entries.Count == 1 && book.CanWrite && !book.ShouldResume, "失败后保留整批，重启不反复请求");
            reply = "{}";
            RunToEnd(book.WritePending(config));
            Expect(book.PendingTurns == 8 && book.CanWrite, "空正文允许重试");
            Expect(!Add(book, 17), "新一轮不重复触发失败批次");
            reply = "{\"body\":\"我收到了花种。\\n\\n明天再来看看它。\"}";
            RunToEnd(book.WritePending(config));
            book = Open();
            Expect(book.Entries.Count == 2 && book.PendingTurns == 1, "恢复写作后没有重写第一篇");
            Expect(book.Entries[1].body.Contains("\n\n") && book.Entries[1].time == "2026-12-20 00:09", "保留段落和落款");
            material = requests[requests.Count - 1].messages[1].content;
            Expect(material.Contains("问题09") && material.Contains("回答16") &&
                   !material.Contains("问题08") && !material.Contains("问题17"), "重试仍取原来的八轮");
            Expect(warnings.Count == 0 && !book.HasUnsavedChanges, "正常写入无警告");

            File.WriteAllText(book.SavePath, "{}");
            book = Open();
            Expect(book.Entries.Count == 2 && book.PendingTurns == 1, "恢复备份中的正文与素材");
            Expect(File.Exists(book.SavePath + ".invalid") && warnings.Count == 2, "隔离损坏的主存档");
            Expect(Open().Entries.Count == 2 && warnings.Count == 2, "修复后再次读档");

            // 失败后若玩家没有手动重试，下一批满八轮时仍可按先后顺序补写。
            for (int i = 18; i <= 24; i++) Expect(Add(book, i) == (i == 24), "第三批");
            reply = null;
            RunToEnd(book.WritePending(config));
            for (int i = 25; i <= 32; i++) Expect(Add(book, i) == (i == 32), "失败后攒满下一批");
            int before = requests.Count;
            reply = "{\"body\":\"我给风信子浇了水。\"}";
            RunToEnd(book.WritePending(config));
            Expect(requests.Count == before + 2 && requests[before].messages[1].content.Contains("问题17") &&
                   requests[before + 1].messages[1].content.Contains("问题25"), "依次处理两批");
            book = Open();
            Expect(book.Entries.Count == 4 && book.PendingTurns == 0 && !book.ShouldResume, "补写后不重复请求");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(config);
            UnityEngine.Object.DestroyImmediate(character);
            if (Directory.Exists(directory))
            {
                foreach (string file in Directory.GetFiles(directory, "character_test.json*")) File.Delete(file);
                Directory.Delete(directory);
            }
        }
        Debug.Log("[日记] 离线验证通过，已检查八轮分批、重启续写、失败重试和备份恢复。");
    }

    private static void RunToEnd(IEnumerator action)
    {
        while (action.MoveNext())
            if (action.Current is IEnumerator nested) RunToEnd(nested);
    }

    private static void Expect(bool ok, string check)
    {
        if (!ok) throw new InvalidOperationException("[日记] 验证未通过：" + check);
    }
}
#endif
