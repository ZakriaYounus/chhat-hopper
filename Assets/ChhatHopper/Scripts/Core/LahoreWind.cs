using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// ONLINE FEATURE (own REST call, Week 9 Part 1): fetches the live wind in Lahore from the free
/// Open-Meteo weather API with UnityWebRequest. Basant is all about wind, so the real wind becomes
/// today's "Basant Wind" coin bonus (up to +25%).
/// No internet, a timeout or a bad reply: the game keeps working with calm wind (no bonus) and a friendly message.
/// The result is cached for the session; it is never saved, so a stale bonus can't stick.
/// </summary>
public static class LahoreWind
{
    const string Url = "https://api.open-meteo.com/v1/forecast?latitude=31.55&longitude=74.34&current=wind_speed_10m&timezone=Asia%2FKarachi";
    const int TimeoutSeconds = 6;
    const float MaxBonus = 0.25f;           // +25% coins at 25 km/h or more
    const float KmhForMaxBonus = 25f;

    public enum Status { NotStarted, Loading, Online, Offline }

    public static Status State { get; private set; } = Status.NotStarted;
    /// <summary>Wind speed in km/h (0 when offline).</summary>
    public static float WindKmh { get; private set; }
    /// <summary>Coin multiplier for this session: 1 = no bonus.</summary>
    public static float CoinMultiplier => State == Status.Online ? 1f + MaxBonus * Mathf.Clamp01(WindKmh / KmhForMaxBonus) : 1f;
    public static int BonusPercent => Mathf.RoundToInt((CoinMultiplier - 1f) * 100f);

    public static event Action Changed;

    [Serializable] class Current { public float wind_speed_10m; }
    [Serializable] class Reply { public Current current; }

    /// <summary>Starts the request once per session (later calls do nothing).</summary>
    public static void FetchOnce(MonoBehaviour host)
    {
        if (State != Status.NotStarted || host == null) return;
        State = Status.Loading;
        host.StartCoroutine(Fetch());
    }

    static IEnumerator Fetch()
    {
        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            Finish(false, 0f, "no network");
            yield break;
        }
        using var request = UnityWebRequest.Get(Url);
        request.timeout = TimeoutSeconds;
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Finish(false, 0f, request.error);
            yield break;
        }
        try
        {
            var reply = JsonUtility.FromJson<Reply>(request.downloadHandler.text);
            if (reply?.current == null) throw new FormatException("no 'current' block");
            Finish(true, Mathf.Max(0f, reply.current.wind_speed_10m), null);
        }
        catch (Exception e)
        {
            Finish(false, 0f, e.Message);
        }
    }

    static void Finish(bool ok, float kmh, string error)
    {
        State = ok ? Status.Online : Status.Offline;
        WindKmh = kmh;
        if (!ok) Debug.Log("Chhat Hopper: live wind unavailable (" + error + "), playing with calm wind.");
        Changed?.Invoke();
    }

    /// <summary>One line for the menu / result screen.</summary>
    public static string Describe() => State switch
    {
        Status.Loading => "Checking the wind over Lahore...",
        Status.Online => BonusPercent > 0
            ? $"Live Lahore wind: {WindKmh:0} km/h  ·  Basant bonus +{BonusPercent}% coins!"
            : $"Live Lahore wind: {WindKmh:0} km/h  ·  calm day, no bonus",
        Status.Offline => "Offline - no live wind today, the game plays normally.",
        _ => ""
    };
}
