using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ProCommVR.Editor;
using UnityEngine;

namespace ProCommVR.Hospital.BedsideActions.Tests
{
    /// <summary>
    /// electric-beds-actions-in-order (roadmap 34 + 36): the electric bed (ElectricBedBuilder, ElectricBed) and the order
    /// of the bedside actions (BedsideActions without an AI patient: the events are only recorded in Sent). Edit mode,
    /// no scene: a bed is built at the origin and removed after each test.
    /// </summary>
    public class ElectricBedTests
    {
        private const float Length = 2f;
        private const float Width = 1.02f;
        private const float Mattress = 0.5f;

        private readonly List<GameObject> _made = new();

        [TearDown]
        public void RemoveObjects()
        {
            foreach (var go in _made.Where(g => g != null))
                Object.DestroyImmediate(go);
            _made.Clear();
        }

        private ElectricBed NewBed()
        {
            var root = new GameObject("Test Room");
            _made.Add(root);
            return ElectricBedBuilder.Build(root.transform, "Bed", Length, Width, Mattress).GetComponent<ElectricBed>();
        }

        /// <summary>BedsideActions with sit_up = raising the bed and give_water = a cup, enabled by hand (edit mode).</summary>
        private (BedsideActions Actions, RaiseBedAction Raise, HandOverItem Cup) NewActions(ElectricBed bed)
        {
            var hint = new GameObject("Hint");
            hint.transform.SetParent(bed.transform, false);
            var raise = bed.transform.Find("Remote").gameObject.AddComponent<RaiseBedAction>();
            raise.Configure(bed, hint);
            var cupObject = new GameObject("Cup");
            _made.Add(cupObject);
            var cup = cupObject.AddComponent<HandOverItem>();
            var actionsObject = new GameObject("Bedside Actions");
            _made.Add(actionsObject);
            var actions = actionsObject.AddComponent<BedsideActions>();
            actions.Configure(null, new[]
            {
                new BedsideActions.Binding { Action = "sit_up", Event = "helped_sit_up", Target = raise },
                new BedsideActions.Binding { Action = "give_water", Event = "gave_water", Target = cup },
            }, bed);
            Invoke(actions, "OnEnable");
            actions.ResetAll();
            return (actions, raise, cup);
        }

        private static void Invoke(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.Invoke(target, args);

        private static Bounds BoundsOf(GameObject go) =>
            go.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });

        // ---- The bed ---------------------------------------------------------------------------------------------------

        [Test]
        public void BedHasTheKenneyFootprintAndItsParts()
        {
            var bed = NewBed();
            var size = BoundsOf(bed.gameObject).size;
            Assert.That(size.x, Is.EqualTo(Width).Within(0.01f), "width");
            Assert.That(size.z, Is.InRange(Length - 0.05f, Length + 0.001f), "length: inside the footprint (the remote hangs inside it too)");
            foreach (var part in new[] { "Frame", "Headboard", "Footboard", "Mattress_Foot", "HeadSection/Mattress_Head", "HeadSection/Pillow",
                         "Remote/Body", "Remote/Button_Up", "Remote/Button_Down", "CordAnchor", "Cord", "Rail_Left", "Rail_Right" })
                Assert.That(bed.transform.Find(part), Is.Not.Null, part);
            Assert.That(bed.HeadSection, Is.EqualTo(bed.transform.Find("HeadSection")));
            Assert.That(bed.HeadSection.localPosition.y, Is.EqualTo(Mattress).Within(0.001f), "the hinge at the top of the mattress");
            Assert.That(ElectricBedBuilder.IsMoving(bed.HeadSection) && ElectricBedBuilder.IsMoving(bed.transform.Find("Remote")), "moving parts are not static");
        }

        [Test]
        public void AngleStaysBetweenFlatAndMaxAndTheHeadEndGoesUp()
        {
            var bed = NewBed();
            var pillow = bed.HeadSection.Find("Pillow");
            var flatY = pillow.position.y;
            bed.SetAngle(200f);
            Assert.That(bed.Angle, Is.EqualTo(bed.MaxAngle));
            Assert.That(pillow.position.y - flatY, Is.GreaterThan(0.25f), "the head end goes up (the pillow is 0.39 m from the hinge)");
            bed.SetAngle(-10f);
            Assert.That(bed.Angle, Is.EqualTo(0f));
            Assert.That(pillow.position.y, Is.EqualTo(flatY).Within(0.001f), "flat again");
        }

        [Test]
        public void RaisedAndLoweredFireOncePerCrossing()
        {
            var bed = NewBed();
            int raised = 0, lowered = 0;
            bed.RaisedPastHalf += () => raised++;
            bed.Lowered += () => lowered++;
            bed.SetAngle(bed.MaxAngle * 0.3f);
            bed.SetAngle(0f);
            Assert.That((raised, lowered), Is.EqualTo((0, 0)), "a little up and down: nothing");
            bed.SetAngle(bed.MaxAngle * 0.6f);
            bed.SetAngle(bed.MaxAngle);
            bed.SetAngle(bed.MaxAngle * 0.2f);
            Assert.That((raised, lowered), Is.EqualTo((1, 0)), "past half once, not flat yet");
            bed.SetAngle(0f);
            Assert.That((raised, lowered), Is.EqualTo((1, 1)), "flat again");
            bed.SetAngle(bed.MaxAngle);
            Assert.That(raised, Is.EqualTo(2), "past half again");
        }

        [Test]
        public void ResetBedIsFlatWithoutEvents()
        {
            var bed = NewBed();
            var lowered = 0;
            bed.Lowered += () => lowered++;
            bed.SetAngle(bed.MaxAngle);
            bed.ResetBed();
            Assert.That(bed.IsFlat && !bed.IsRaised && lowered == 0);
        }

        // ---- hospital-kit: the bed of the hospital download -----------------------------------------------------------

        private ElectricBed NewKitBed()
        {
            if (ElectricBedBuilder.KitBedPrefab == null)
                Assert.Ignore("No hospital kit (ProCommVR > Setup > Hospital Kit).");
            var root = new GameObject("Test Room");
            _made.Add(root);
            return ElectricBedBuilder.BuildKit(root.transform, "Bed").GetComponent<ElectricBed>();
        }

        [Test]
        public void KitBedHasLiamsWorkingParts()
        {
            var bed = NewKitBed();
            foreach (var part in new[] { "HeadSection/Mattress_Head", "HeadSection/Pillow", "Remote/Body", "Remote/Button_Up",
                         "Remote/Button_Down", "CordAnchor", "Cord" })
                Assert.That(bed.transform.Find(part), Is.Not.Null, part);
            Assert.That(bed.HeadSection, Is.EqualTo(bed.transform.Find("HeadSection")));
            var size = BoundsOf(bed.gameObject).size;
            Assert.That(size.z, Is.InRange(2.1f, 2.2f), "a real hospital bed: 2.15 m");
            var mattress = BoundsOf(bed.HeadSection.Find("Mattress_Head").gameObject);
            Assert.That(bed.HeadSection.localPosition.y, Is.EqualTo(mattress.max.y).Within(0.005f), "the hinge at the top of the mattress");
            Assert.That(mattress.center.z, Is.LessThan(bed.HeadSection.position.z), "the back rest is on the head side (-Z) of the hinge");
            Assert.That(bed.transform.Find("Remote").position.z, Is.GreaterThan(0.8f), "the remote on the footboard (+Z)");
            Assert.That(ElectricBedBuilder.IsMoving(bed.HeadSection) && ElectricBedBuilder.IsMoving(bed.transform.Find("Remote")), "moving parts are not static");
        }

        [Test]
        public void KitBedHeadEndGoesUpAndFlatAgain()
        {
            var bed = NewKitBed();
            // The kit's parts have their pivot at the bed's origin (as exported): measure the pillow's bounds.
            var pillow = bed.HeadSection.Find("Pillow").GetComponent<Renderer>();
            var flat = pillow.bounds.center;
            bed.SetAngle(bed.MaxAngle);
            var raised = pillow.bounds.center;
            Assert.That(raised.y - flat.y, Is.GreaterThan(0.3f), $"the head end goes up (hinge z {bed.HeadSection.position.z:0.00}, pillow {flat} -> {raised})");
            Assert.That(raised.z, Is.GreaterThan(flat.z), "towards the hinge, above the bed");
            bed.SetAngle(0f);
            Assert.That(pillow.bounds.center.y, Is.EqualTo(flat.y).Within(0.001f), "flat again");
        }

        // ---- The order of the actions ------------------------------------------------------------------------------------

        [Test]
        public void RaisingAfterHisYesHelpsHimSitUp()
        {
            var bed = NewBed();
            var (actions, raise, _) = NewActions(bed);
            raise.Unlock();
            bed.SetAngle(bed.MaxAngle * 0.4f);
            Assert.That(raise.IsDone, Is.False, "below half: not yet");
            bed.SetAngle(bed.MaxAngle * 0.75f);
            Assert.That(raise.IsDone && actions.Done.Contains("helped_sit_up"));
            Assert.That(actions.Sent, Is.EqualTo(new[] { "helped_sit_up" }), "not also unasked");
        }

        [Test]
        public void RaisingWithoutHisYesIsUnaskedOnceUntilFlat()
        {
            var bed = NewBed();
            var (actions, raise, _) = NewActions(bed);
            bed.SetAngle(bed.MaxAngle);
            bed.SetAngle(bed.MaxAngle * 0.3f);
            bed.SetAngle(bed.MaxAngle);
            Assert.That(raise.IsDone, Is.False);
            Assert.That(actions.Sent, Is.EqualTo(new[] { "bed_raised_unasked" }), "once, even raised twice");
            bed.SetAngle(0f);
            bed.SetAngle(bed.MaxAngle);
            Assert.That(actions.Sent, Is.EqualTo(new[] { "bed_raised_unasked", "bed_lowered", "bed_raised_unasked" }));
        }

        [Test]
        public void FlatAgainAfterSittingUpMakesSitUpPossibleAgain()
        {
            var bed = NewBed();
            var (actions, raise, _) = NewActions(bed);
            raise.Unlock();
            bed.SetAngle(bed.MaxAngle);
            bed.SetAngle(0f);
            Assert.That(!raise.IsDone && !raise.IsUnlocked && !actions.Done.Contains("helped_sit_up"), "locked again, he has to say yes again");
            raise.Unlock();
            bed.SetAngle(bed.MaxAngle);
            Assert.That(actions.Sent, Is.EqualTo(new[] { "helped_sit_up", "bed_lowered", "helped_sit_up" }));
        }

        [Test]
        public void LyingFlatHeDoesNotTakeTheGlass()
        {
            var bed = NewBed();
            var (actions, _, cup) = NewActions(bed);
            cup.Unlock();
            Assert.That(actions.LyingFlat && cup.CanHandOver != null && !cup.CanHandOver(), "flat: no");
            Invoke(actions, "OnDrinkRefused", cup);
            Assert.That(actions.Sent.Last(), Is.EqualTo("water_while_lying"));
            Assert.That(cup.IsUnlocked && !cup.IsDone, "the cup stays unlocked");
            bed.SetAngle(bed.MaxAngle);
            Assert.That(!actions.LyingFlat && cup.CanHandOver(), "sitting up: yes");
        }

        [Test]
        public void ANewConversationLowersTheBed()
        {
            var bed = NewBed();
            var (actions, raise, _) = NewActions(bed);
            raise.Unlock();
            bed.SetAngle(bed.MaxAngle);
            actions.ResetAll();
            Assert.That(bed.IsFlat && !raise.IsDone && !raise.IsUnlocked);
            Assert.That(actions.Sent, Is.Empty, "lowered without an event");
        }
    }
}
