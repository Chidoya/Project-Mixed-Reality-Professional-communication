using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;

namespace ProCommVR.Hospital.AiTalk
{
    /// <summary>
    /// Praat met Tools/AiServer: /session/start, /turn/audio en /session/{id}/end.
    /// Gooit nooit een exception naar buiten: bij een fout komt er een lokaal antwoord terug
    /// (settings.fallbackReply) met localFallback = true en de fout in error.
    /// </summary>
    public class AiTalkClient
    {
        private const string LogPrefix = "[AiTalk] ";
        private readonly AiTalkSettings _settings;

        public string SessionId { get; private set; }
        public bool HasSession => !string.IsNullOrEmpty(SessionId);

        private readonly string _scenarioId;

        /// <summary>scenarioId leeg = settings.scenarioId.</summary>
        public AiTalkClient(AiTalkSettings settings, string scenarioId = null)
        {
            _settings = settings;
            _scenarioId = string.IsNullOrEmpty(scenarioId) ? settings.scenarioId : scenarioId;
        }

        private string Url(string path) => _settings.serverUrl.TrimEnd('/') + path;
        private int Timeout => Mathf.CeilToInt(_settings.requestTimeoutSeconds);

        /// <summary>
        /// Case, guide en grenzen van het scenario (GET /scenarios/{id}/meta), zonder sessie: voor de briefing in de lobby.
        /// Null bij een fout (bv. de server draait nog niet).
        /// </summary>
        public async Awaitable<AiScenarioMeta> GetScenarioMeta()
        {
            var dayQuery = $"?day={UnityWebRequest.EscapeURL(PatientDayState.DayToAsk(_scenarioId, _settings.forceDay))}" +
                           $"&avoid_worry={UnityWebRequest.EscapeURL(PatientDayState.AvoidWorry(_scenarioId))}";
            using var request = UnityWebRequest.Get(Url($"/scenarios/{_scenarioId}/meta{dayQuery}"));
            request.timeout = Timeout;
            var (ok, _) = await Send(request);
            if (!ok)
                return null;
            try
            {
                var meta = JsonUtility.FromJson<AiScenarioMeta>(request.downloadHandler.text);
                if (meta?.day != null && meta.day.Present)
                    PatientDayState.Set(_scenarioId, meta.day);
                return meta;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"{LogPrefix}JSON van /scenarios/{_scenarioId}/meta onleesbaar: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// Het startverzoek: met de dag die de briefing al lootte (zodat klembord en gesprek dezelfde dag hebben), anders
        /// Force Day of "random", en de zorg van de vorige playthrough om te vermijden.
        /// </summary>
        public string StartRequestJson() => JsonUtility.ToJson(new AiStartRequest
        {
            scenario_id = _scenarioId,
            nurse_name = NurseName.For(_settings), // nurse-name-entry: the name typed on the clipboard
            day = PatientDayState.DayToAsk(_scenarioId, _settings.forceDay),
            avoid_worry = PatientDayState.AvoidWorry(_scenarioId),
        });

        /// <summary>Start een sessie. Geeft de openingszin terug, of een lokaal antwoord bij een fout.</summary>
        public async Awaitable<AiTurn> StartSession()
        {
#if UNITY_EDITOR
            if (_settings.autoStartServerInEditor)
                await WaitForServer(_settings.serverStartWaitSeconds);
#endif
            var body = StartRequestJson();
            using var request = new UnityWebRequest(Url("/session/start"), UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = Timeout,
            };
            request.SetRequestHeader("Content-Type", "application/json");
            var (ok, ms) = await Send(request);
            if (!ok)
                return Fallback(Describe(request));
            try
            {
                var response = JsonUtility.FromJson<AiStartResponse>(request.downloadHandler.text);
                if (response == null || string.IsNullOrEmpty(response.session_id) || response.opening == null)
                    return Fallback("onverwacht antwoord op /session/start");
                SessionId = response.session_id;
                IsEnded = false;
                if (response.opening.day != null && response.opening.day.Present)
                    PatientDayState.Set(_scenarioId, response.opening.day);
                response.opening.roundTripMs = ms;
                Debug.Log($"{LogPrefix}Sessie {SessionId} gestart ({_scenarioId}) in {ms} ms.");
                return response.opening;
            }
            catch (Exception e)
            {
                return Fallback($"JSON van /session/start onleesbaar: {e.Message}");
            }
        }

        /// <summary>
        /// bedside-actions: een gedane actie aan het bed (POST /session/{id}/event, bv. gave_water). Geeft het gelogde event
        /// terug met een korte reactie en zijn stem, of null bij een fout (de actie zelf blijft gedaan).
        /// </summary>
        public async Awaitable<AiTurn> SendEvent(string eventName)
        {
            if (!HasSession || string.IsNullOrEmpty(eventName))
                return null;
            var body = JsonUtility.ToJson(new AiEventRequest { @event = eventName });
            using var request = new UnityWebRequest(Url($"/session/{SessionId}/event"), UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = Timeout,
            };
            request.SetRequestHeader("Content-Type", "application/json");
            var (ok, _) = await Send(request);
            if (!ok)
            {
                Debug.LogWarning($"{LogPrefix}Event {eventName} niet verstuurd: {Describe(request)}");
                return null;
            }
            try
            {
                return JsonUtility.FromJson<AiTurn>(request.downloadHandler.text);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"{LogPrefix}JSON van /event onleesbaar: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// shift-handover: one line spoken with a Piper voice (POST /speak), as an AudioClip; null on an error (the
        /// caller then shows the subtitle only). Needs no session.
        /// </summary>
        public async Awaitable<AudioClip> Speak(string text, string voice, float lengthScale = 1f)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;
            var body = JsonUtility.ToJson(new AiSpeakRequest { text = text, voice = voice ?? "", length_scale = lengthScale });
            using var request = new UnityWebRequest(Url("/speak"), UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = Timeout,
            };
            request.SetRequestHeader("Content-Type", "application/json");
            var (ok, _) = await Send(request);
            if (!ok)
            {
                Debug.LogWarning($"{LogPrefix}/speak failed: {Describe(request)}");
                return null;
            }
            try
            {
                var response = JsonUtility.FromJson<AiSpeakResponse>(request.downloadHandler.text);
                return string.IsNullOrEmpty(response?.audio_wav_base64)
                    ? null
                    : WavUtility.ToAudioClip(Convert.FromBase64String(response.audio_wav_base64), "speak");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"{LogPrefix}JSON van /speak onleesbaar: {e.Message}");
                return null;
            }
        }

        /// <summary>Stuurt één opname (wav, 16 kHz mono) en geeft de beurt terug. Retry of fout: lokaal antwoord.</summary>
        public async Awaitable<AiTurn> SendAudio(byte[] wav)
        {
            if (!HasSession)
                return Fallback("geen sessie (server niet bereikbaar bij de start?)");
            var form = new List<IMultipartFormSection>
            {
                new MultipartFormDataSection("session_id", SessionId),
                new MultipartFormFileSection("audio", wav, "speech.wav", "audio/wav"),
            };
            using var request = UnityWebRequest.Post(Url("/turn/audio"), form);
            request.timeout = Timeout;
            var (ok, ms) = await Send(request);
            if (!ok)
                return Fallback(Describe(request));
            try
            {
                var turn = JsonUtility.FromJson<AiTurn>(request.downloadHandler.text);
                if (turn == null)
                    return Fallback("leeg antwoord op /turn/audio");
                turn.roundTripMs = ms;
                if (turn.echo)
                {
                    // conversation-quick-fixes: the microphone heard the patient's own line; not a turn, no "say that again"
                    turn.ignored = true;
                    Debug.LogWarning($"{LogPrefix}Echo van de eigen zin van de patiënt genegeerd ('{turn.transcript}').");
                    return turn;
                }
                LogTiming(turn);
                if (turn.retry)
                {
                    var fallback = Fallback(null);
                    fallback.retry = true;
                    fallback.transcript = turn.transcript;
                    fallback.timings_ms = turn.timings_ms;
                    fallback.roundTripMs = ms;
                    Debug.Log($"{LogPrefix}Niet verstaan ('{turn.transcript}'), vraag opnieuw.");
                    return fallback;
                }
                return turn;
            }
            catch (Exception e)
            {
                return Fallback($"JSON van /turn/audio onleesbaar: {e.Message}");
            }
        }

        /// <summary>Een getypte zin in plaats van spraak (POST /turn/text): voor tests, zonder stem in het antwoord.</summary>
        public async Awaitable<AiTurn> SendText(string text)
        {
            if (!HasSession)
                return Fallback("geen sessie (server niet bereikbaar bij de start?)");
            var body = JsonUtility.ToJson(new AiTextRequest { session_id = SessionId, text = text });
            using var request = new UnityWebRequest(Url("/turn/text"), UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = Timeout,
            };
            request.SetRequestHeader("Content-Type", "application/json");
            var (ok, ms) = await Send(request);
            if (!ok)
                return Fallback(Describe(request));
            try
            {
                var turn = JsonUtility.FromJson<AiTurn>(request.downloadHandler.text);
                if (turn == null)
                    return Fallback("leeg antwoord op /turn/text");
                turn.roundTripMs = ms;
                turn.transcript = text;
                return turn;
            }
            catch (Exception e)
            {
                return Fallback($"JSON van /turn/text onleesbaar: {e.Message}");
            }
        }

        /// <summary>
        /// Sluit de sessie (reden bv. "time_up"); de server bewaart het transcript in Tools/AiServer/sessions.
        /// De sessie-id blijft bewaard, zodat RequestDebrief daarna nog werkt.
        /// </summary>
        public async Awaitable EndSession(string reason = null)
        {
            if (!HasSession || IsEnded)
                return;
            IsEnded = true;
            var id = SessionId;
            var body = JsonUtility.ToJson(new AiEndRequest { reason = reason });
            using var request = new UnityWebRequest(Url($"/session/{id}/end"), UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = 5,
            };
            request.SetRequestHeader("Content-Type", "application/json");
            var (ok, _) = await Send(request);
            if (ok)
                Debug.Log($"{LogPrefix}Sessie {id} afgesloten: {request.downloadHandler.text}");
            else
                Debug.LogWarning($"{LogPrefix}Sessie {id} afsluiten mislukt: {Describe(request)}");
        }

        public bool IsEnded { get; private set; }

        /// <summary>Beoordeling met de rubric (duurt 20 tot 40 s). Bij een fout: AiDebrief met error.</summary>
        public async Awaitable<AiDebrief> RequestDebrief()
        {
            if (!HasSession)
                return new AiDebrief { error = "geen sessie" };
            using var request = new UnityWebRequest(Url($"/session/{SessionId}/debrief"), UnityWebRequest.kHttpVerbPOST)
            {
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = Mathf.CeilToInt(_settings.debriefTimeoutSeconds),
            };
            var (ok, ms) = await Send(request);
            if (!ok)
            {
                var error = Describe(request);
                Debug.LogWarning(LogPrefix + "Nabespreking mislukt: " + error);
                return new AiDebrief { error = error };
            }
            try
            {
                var debrief = JsonUtility.FromJson<AiDebrief>(request.downloadHandler.text);
                debrief.roundTripMs = ms;
                Debug.Log($"{LogPrefix}Nabespreking: {debrief.total_score}/{debrief.max_score} in {ms} ms.");
                return debrief;
            }
            catch (Exception e)
            {
                return new AiDebrief { error = "JSON van /debrief onleesbaar: " + e.Message };
            }
        }

        /// <summary>
        /// Wacht tot /health antwoordt (de server luistert pas na het opwarmen). Gebruikt in de Editor als
        /// AiServerLauncher de server net gestart heeft. Geeft false na maxSeconds.
        /// </summary>
        public async Awaitable<bool> WaitForServer(float maxSeconds)
        {
            var watch = Stopwatch.StartNew();
            var logged = false;
            while (watch.Elapsed.TotalSeconds < maxSeconds)
            {
                using (var request = UnityWebRequest.Get(Url("/health")))
                {
                    request.timeout = 2;
                    var (ok, _) = await Send(request);
                    if (ok)
                    {
                        if (logged)
                            Debug.Log($"{LogPrefix}AI-server klaar na {watch.Elapsed.TotalSeconds:F1} s.");
                        return true;
                    }
                }
                if (!logged)
                {
                    Debug.Log($"{LogPrefix}Wachten op de AI-server ({_settings.serverUrl})...");
                    logged = true;
                }
                await Awaitable.WaitForSecondsAsync(0.5f);
            }
            Debug.LogWarning($"{LogPrefix}AI-server na {maxSeconds:F0} s nog niet klaar.");
            return false;
        }

        private static async Awaitable<(bool ok, int ms)> Send(UnityWebRequest request)
        {
            var watch = Stopwatch.StartNew();
            var op = request.SendWebRequest();
            while (!op.isDone)
                await Awaitable.NextFrameAsync();
            return (request.result == UnityWebRequest.Result.Success, (int)watch.ElapsedMilliseconds);
        }

        /// <summary>Eén regel per beurt in de Console; een waarschuwing als de beurt traag was (> 10 s).</summary>
        private static void LogTiming(AiTurn turn)
        {
            var t = turn.timings_ms;
            if (t == null)
                return;
            var line = $"{LogPrefix}Beurt: totaal {turn.roundTripMs} ms (server {t.request_total_ms}: " +
                       $"spraak->tekst {t.stt_ms}, classifier {t.classify_ms} ms/{t.classify_calls}x, " +
                       $"actor {t.actor_ms} ms/{t.actor_calls}x, tekst->spraak {t.tts_ms})";
            if (turn.roundTripMs > 10000)
                Debug.LogWarning(line + " -- TRAAG");
            else
                Debug.Log(line);
        }

        private string Describe(UnityWebRequest request)
        {
            if (request.result == UnityWebRequest.Result.ConnectionError && request.error == "Request timeout")
                return $"AI-server antwoordde niet binnen {Timeout} s (te traag, niet onbereikbaar). " +
                       "Kijk in het serverconsole naar 'slow turn' / 'NOT fully on the GPU', of verhoog requestTimeoutSeconds.";
            if (request.result == UnityWebRequest.Result.ConnectionError)
                return $"AI-server niet bereikbaar op {_settings.serverUrl} ({request.error}). Start Tools/AiServer/server.py.";
            var text = request.downloadHandler?.text;
            return $"HTTP {request.responseCode}: {request.error} {text}";
        }

        private AiTurn Fallback(string error)
        {
            if (!string.IsNullOrEmpty(error))
                Debug.LogWarning(LogPrefix + error);
            return new AiTurn
            {
                reply = _settings.fallbackReply,
                emotion = "",
                animation = "",
                pose = "Unchanged",
                labels = Array.Empty<string>(),
                localFallback = true,
                error = error,
            };
        }
    }
}
