using System;
using System.Collections;
using System.Globalization;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>时间始终来自设备。只查询公网 IP 对应的城市，天气异常不影响主界面。</summary>
public sealed class TimeWeatherDisplay : MonoBehaviour
{
    private const string LocationUrl = "https://ipwho.is/?fields=success,city,region,latitude,longitude&lang=zh-CN";
    private const string ForecastUrl = "https://api.open-meteo.com/v1/forecast?latitude={0:F1}&longitude={1:F1}&current=temperature_2m,weather_code&forecast_days=1";
    private const int RefreshMinutes = 15;

    [Serializable] private class City
    {
        public bool success;
        public string city, region;
        public float latitude = float.NaN, longitude = float.NaN;
    }

    [Serializable] private class Report { public Current current = new Current(); }
    [Serializable] private class Current
    {
        public float temperature_2m = float.NaN;
        public int weather_code = -1;
    }

    private MainPanel main;
    private Text clock, location, weather, temperature;
    private Image sun;
    private WeatherSymbol symbol;
    private int minute = -1;
    private double tick;
    private DateTime refreshAfter;
    private bool requesting;
    private Tween digits;
    private UnityWebRequest request;

    private void Awake()
    {
        main = GetComponentInParent<MainPanel>();
        clock = transform.Find("TubeClock/TimeText").GetComponent<Text>();
        location = transform.Find("LocationText").GetComponent<Text>();
        weather = transform.Find("WeatherText").GetComponent<Text>();
        temperature = transform.Find("TemperatureText").GetComponent<Text>();
        sun = transform.Find("WeatherIcon").GetComponent<Image>();
        symbol = WeatherSymbol.Create(sun);
        foreach (Text label in new[] { location, weather, temperature })
        {
            label.supportRichText = false;
            label.resizeTextMaxSize = label.fontSize;
            label.resizeTextMinSize = 19;
            label.resizeTextForBestFit = true;
        }
        location.text = "定位中";
        ShowUnavailable("…");
    }

    private void OnEnable()
    {
        SyncTime(DateTime.Now, true);
        RefreshIfDue();
    }

    private void OnDisable()
    {
        digits?.Kill();
        if (request != null)
        {
            request.Abort();
            request.Dispose();
            request = null;
        }
        StopAllCoroutines();
        requesting = false;
    }

    private void OnApplicationFocus(bool focus)
    {
        if (!focus || !isActiveAndEnabled) return;
        SyncTime(DateTime.Now);
        RefreshIfDue();
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused) OnApplicationFocus(true);
    }

    private void Update()
    {
        if (Time.unscaledTimeAsDouble < tick) return;
        tick = Time.unscaledTimeAsDouble + .4;
        DateTime now = DateTime.Now;
        if (minute != now.Hour * 60 + now.Minute) SyncTime(now);
        RefreshIfDue();
    }

    private void SyncTime(DateTime now, bool immediate = false)
    {
        digits?.Kill();
        minute = now.Hour * 60 + now.Minute;
        clock.text = now.ToString("HH:mm", CultureInfo.InvariantCulture);
        main.SyncRoom(now.Hour, immediate);
    }

    internal void RollDigits()
    {
        string hour = clock.text.Substring(0, 3);
        int end = minute % 60;
        digits = DOVirtual.Int(0, 7, .32f, step =>
            clock.text = hour + ((end + (7 - step) * 7) % 60).ToString("00"))
            .SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject)
            .OnKill(() => digits = null);
    }

    private void RefreshIfDue()
    {
        if (!requesting && DateTime.UtcNow >= refreshAfter) StartCoroutine(Refresh());
    }

    private IEnumerator Fetch(string url, Action<string> receive)
    {
        request = UnityWebRequest.Get(url);
        request.timeout = 7;
        yield return request.SendWebRequest();
        string json = request.result == UnityWebRequest.Result.Success ? request.downloadHandler.text : null;
        request.Dispose();
        request = null;
        if (!string.IsNullOrWhiteSpace(json))
        {
            try { receive(json); }
            catch (ArgumentException) { /* 非预期响应按本次查询失败处理。 */ }
        }
    }

    private IEnumerator Refresh()
    {
        requesting = true;
        City city = new City();
        yield return Fetch(LocationUrl, json => JsonUtility.FromJsonOverwrite(json, city));
        string name = string.IsNullOrWhiteSpace(city.city) ? city.region : city.city;
        bool located = city.success && !string.IsNullOrWhiteSpace(name) &&
            Mathf.Abs(city.latitude) <= 90 && Mathf.Abs(city.longitude) <= 180;
        bool ready = false;
        if (located)
        {
            name = name.Trim();
            if (name.Length > 2 && name.EndsWith("市", StringComparison.Ordinal))
                name = name.Substring(0, name.Length - 1);
            location.text = name.Length > 6 ? name.Substring(0, 5) + "…" : name;
            string url = string.Format(CultureInfo.InvariantCulture, ForecastUrl, city.latitude, city.longitude);
            yield return Fetch(url, json => ready = ApplyWeather(json));
        }
        else location.text = "未定位";

        if (!ready) ShowUnavailable("离线");
        refreshAfter = DateTime.UtcNow.AddMinutes(ready ? RefreshMinutes : 2);
        requesting = false;
    }

    internal bool ApplyWeather(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Contains("null")) return false;
        var report = new Report();
        try { JsonUtility.FromJsonOverwrite(json, report); }
        catch (ArgumentException) { return false; }
        var data = report.current;
        if (data == null || !(data.temperature_2m >= -100 && data.temperature_2m <= 70)) return false;
        string label = Describe(data.weather_code);
        if (label == null) return false;
        weather.text = label;
        temperature.text = Mathf.RoundToInt(data.temperature_2m) + "°C";
        sun.enabled = label == "晴";
        symbol.SetCondition(label);
        return true;
    }

    private void ShowUnavailable(string label)
    {
        weather.text = label;
        temperature.text = "--°C";
        sun.enabled = false;
        symbol.SetCondition(null);
    }

    internal static string Describe(int code) => code switch
    {
        0 or 1 => "晴",
        2 => "多云",
        3 => "阴",
        45 or 48 => "雾",
        51 or 53 or 55 or 61 => "小雨",
        56 or 57 or 66 or 67 => "冻雨",
        63 => "中雨",
        65 => "大雨",
        71 or 73 or 75 or 77 or 85 or 86 => "雪",
        80 or 81 or 82 => "阵雨",
        95 or 96 or 99 => "雷雨",
        _ => null
    };
}
