using System.IO;
using System.Linq;
using ProCommVR.Hospital.BedsideActions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProCommVR.Editor
{
    /// <summary>
    /// hospital-kit: screenshots of the kit bed in Liam's U-ward (flat, raised, the remote) to docs/Screenshots.
    /// Batch: -executeMethod ProCommVR.Editor.HospitalKitShots.RunBatch.
    /// </summary>
    public static class HospitalKitShots
    {
        private const string Scene = "Assets/Scenes/liam_u_afdeling.unity";
        private const string Folder = "docs/Screenshots";

        public static void RunBatch()
        {
            try
            {
                Run();
                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogError("[HospitalKitShots] " + e);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("ProCommVR/Screenshots/Hospital Kit Bed")]
        public static void Run()
        {
            EditorSceneManager.OpenScene(Scene);
            var patients = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("Patient_")).Select(t => t.position).ToList();
            var bed = Object.FindObjectsByType<ElectricBed>(FindObjectsSortMode.None)
                .OrderByDescending(b => patients.Count == 0 ? 0f : patients.Min(p => Vector3.Distance(p, b.transform.position))).First();
            var t = bed.transform;
            var camObject = new GameObject("Kit Shot Camera");
            var cam = camObject.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.02f;
            Directory.CreateDirectory(Folder);

            void Shot(Vector3 localEye, Vector3 localLook, string file)
            {
                cam.transform.position = t.TransformPoint(localEye);
                cam.transform.LookAt(t.TransformPoint(localLook));
                HospitalAssetPrep.Capture(cam, $"{Folder}/{file}");
            }

            bed.SetAngle(0f);
            Shot(new Vector3(-2.2f, 1.1f, 0f), new Vector3(0f, 0.7f, 0f), "hospital_kit_bed_flat_side.png");
            bed.SetAngle(bed.MaxAngle);
            Shot(new Vector3(-2.2f, 1.1f, 0f), new Vector3(0f, 0.7f, 0f), "hospital_kit_bed_raised_side.png");
            var remote = t.Find("Remote");
            Shot(t.InverseTransformPoint(remote.position) + new Vector3(-0.35f, 0.15f, 0.55f), t.InverseTransformPoint(remote.position), "hospital_kit_bed_remote.png");
            bed.SetAngle(0f);
            Object.DestroyImmediate(camObject);
            Debug.Log($"[HospitalKitShots] {bed.name} at {t.position}: 3 screenshots in {Folder}.");
        }
    }
}
