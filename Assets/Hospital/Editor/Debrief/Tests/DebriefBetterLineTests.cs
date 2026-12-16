using System.Collections.Generic;
using NUnit.Framework;
using ProCommVR.Hospital.AiTalk;
using ProCommVR.Scenarios;
using UnityEditor;
using UnityEngine;

namespace ProCommVR.Hospital.Debrief.Tests
{
    /// <summary>
    /// debrief-better-line-heard (roadmap 40): after "You could have said:" the better phrase is always heard or shown.
    /// The day can change an item's better phrase (the worry's help example); the recorded clip then says another sentence,
    /// so the server's live clip is used, and a line without any voice shows its subtitle even when subtitles are off.
    /// Run: Unity -batchmode -runTests -testPlatform EditMode -testFilter ProCommVR.Hospital.Debrief.Tests
    /// </summary>
    public class DebriefBetterLineTests
    {
        private const string Key = "s1_item5_better";
        private const string Recorded = "Is there something I can arrange for you today, so you worry a little less?";
        private const string DayPhrase = "We could set up a video call so you can see her on her birthday.";

        private readonly List<Object> _made = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made)
                if (o != null)
                    Object.DestroyImmediate(o);
            _made.Clear();
        }

        private T Made<T>(T o) where T : Object
        {
            _made.Add(o);
            return o;
        }

        private DebriefVoiceLibrary Library()
        {
            var lib = Made(ScriptableObject.CreateInstance<DebriefVoiceLibrary>());
            lib.Entries.Add(new DebriefLine(Key, Recorded, Made(AudioClip.Create("recorded", 4410, 1, 44100, false))));
            return lib;
        }

        [Test]
        public void ItemWithTheRecordedTextUsesTheRecordedClip()
        {
            var lib = Library();
            var line = DebriefDirector.BetterLineFor(lib, Key, new DebriefItem { Id = 5, BetterPhrase = Recorded });
            Assert.That(line.Clip, Is.Not.Null.And.EqualTo(lib.Entries[0].Clip));
        }

        [Test]
        public void ItemChangedByTheDayUsesTheLiveClip()
        {
            var live = Made(AudioClip.Create("live", 4410, 1, 44100, false));
            var line = DebriefDirector.BetterLineFor(Library(), Key, new DebriefItem { Id = 5, BetterPhrase = DayPhrase, BetterClip = live });
            Assert.That(line.Text, Is.EqualTo(DayPhrase));
            Assert.That(line.Clip, Is.EqualTo(live), "the day's phrase is said with the server's live voice, not silently");
        }

        [Test]
        public void ItemWithoutPhraseGivesNoLine()
        {
            Assert.That(DebriefDirector.BetterLineFor(Library(), Key, new DebriefItem { Id = 5, BetterPhrase = "" }), Is.Null,
                "no better phrase: no \"You could have said\"");
        }

        [Test]
        public void ParsedItemKeepsTheLiveClip()
        {
            var debrief = new AiDebrief
            {
                end_reason = "stopped",
                max_score = 18,
                items = new[]
                {
                    new AiDebriefItem
                    {
                        id = 5, criterion = "Helps with what weighs most", score = 0, better_phrase = DayPhrase,
                        better_audio_wav_base64 = System.Convert.ToBase64String(SilentWav()),
                    },
                },
            };
            var data = DebriefData.Build(debrief, new List<RecordedTurn>(), null);
            Assert.That(data.Items[0].BetterClip, Is.Not.Null);
            data.ReleaseClips();
            Assert.That(data.Items[0].BetterClip, Is.Null, "the live clip is released with the others");
        }

        [Test]
        public void LineWithoutVoiceShowsItsSubtitleEvenWhenOff()
        {
            var (speaker, bubble) = Speaker();
            var say = speaker.Say(null, DayPhrase);
            say.MoveNext();
            Assert.That(bubble.gameObject.activeSelf, Is.True, "no voice: the subtitle shows even in Prototype1");
            speaker.Stop();
        }

        [Test]
        public void LineWithVoiceKeepsTheSubtitleOff()
        {
            var (speaker, bubble) = Speaker();
            var say = speaker.Say(Made(AudioClip.Create("voice", 4410, 1, 44100, false)), DayPhrase);
            say.MoveNext();
            Assert.That(bubble.gameObject.activeSelf, Is.False, "with a voice the subtitle stays off where it is off");
            speaker.Stop();
        }

        private (DoctorSpeaker, DialogueBubble) Speaker()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/DialogueBubble.prefab");
            Assert.That(prefab, Is.Not.Null, "DialogueBubble prefab");
            var bubbleGo = Made((GameObject)Object.Instantiate(prefab));
            bubbleGo.SetActive(false);
            var doctor = Made(new GameObject("Doctor"));
            var voice = doctor.AddComponent<AudioSource>();
            var speaker = doctor.AddComponent<DoctorSpeaker>();
            var so = new SerializedObject(speaker);
            so.FindProperty("_subtitle").objectReferenceValue = bubbleGo.GetComponent<DialogueBubble>();
            so.FindProperty("_voice").objectReferenceValue = voice;
            so.FindProperty("_showSubtitle").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            return (speaker, bubbleGo.GetComponent<DialogueBubble>());
        }

        private static byte[] SilentWav()
        {
            const int samples = 2205, rate = 22050;
            var data = new byte[44 + samples * 2];
            void Str(int at, string s) { for (var i = 0; i < s.Length; i++) data[at + i] = (byte)s[i]; }
            void I32(int at, int v) => System.BitConverter.GetBytes(v).CopyTo(data, at);
            void I16(int at, short v) => System.BitConverter.GetBytes(v).CopyTo(data, at);
            Str(0, "RIFF"); I32(4, 36 + samples * 2); Str(8, "WAVE"); Str(12, "fmt "); I32(16, 16); I16(20, 1); I16(22, 1);
            I32(24, rate); I32(28, rate * 2); I16(32, 2); I16(34, 16); Str(36, "data"); I32(40, samples * 2);
            return data;
        }
    }
}
