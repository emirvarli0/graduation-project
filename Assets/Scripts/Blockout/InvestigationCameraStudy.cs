using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

/// <summary>Step one: manually selected camera compositions in a separate study scene. No automatic zones yet.</summary>
[DefaultExecutionOrder(-50)]
public sealed class InvestigationCameraStudy : MonoBehaviour
{
    [Serializable]
    public sealed class Shot
    {
        public string title;
        [TextArea] public string purpose;
        public Vector3 position;
        public Vector3 lookAt;
        [Range(25, 75)] public float fieldOfView = 50;
        public Vector3 playerStart;
    }

    public FactoryInvestigationLevel level;
    public Shot[] shots;
    public GameObject interiorPreview;
    public GameObject[] mutedStudyObjects;
    public TextMesh[] doorwayLabels;
    public GameObject[] evidenceNumberLabels;
    public int selectedShot = 1;
    public bool useStudyCamera = true;
    private GUIStyle labelStyle;
    public bool baselineOrthographic = true;
    public float baselineSize = 15.5f;
    public float baselineFov = 60;
    public float baselineNearClip = .3f;
    public Vector3 baselineOffset = new Vector3(-17, 25, -22);
    public Quaternion baselineRotation = Quaternion.LookRotation(new Vector3(17, -25, 22));

    private void Start()
    {
        SelectShot(selectedShot);
    }

    private void Update()
    {
        if (level.PanelOpen) return;
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Alpha1)) SelectShot(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SelectShot(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) SelectShot(2);
        if (Input.GetKeyDown(KeyCode.Alpha0)) UseFollowCamera();
#else
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.digit1Key.wasPressedThisFrame) SelectShot(0);
        if (keyboard.digit2Key.wasPressedThisFrame) SelectShot(1);
        if (keyboard.digit3Key.wasPressedThisFrame) SelectShot(2);
        if (keyboard.digit0Key.wasPressedThisFrame) UseFollowCamera();
#endif
    }

    private void LateUpdate()
    {
        if (useStudyCamera) { ApplyCamera(); UpdateDoorwayLabels(); }
    }

    public void SelectShot(int index)
    {
        if (level == null || shots == null || index < 0 || index >= shots.Length) return;
        var shot = shots[index];
        selectedShot = index;
        useStudyCamera = true;
        level.player.Stop();
        level.ClosePanels();
        level.ApplyFloor(0);
        level.SetCameraOverride(true);
        if (interiorPreview != null) interiorPreview.SetActive(true);
        if (mutedStudyObjects != null) foreach (var item in mutedStudyObjects) if (item != null) item.SetActive(false);
        if (evidenceNumberLabels != null) foreach (var item in evidenceNumberLabels) if (item != null) item.SetActive(index > 0);
        if (Application.isPlaying && level.player.Agent.isOnNavMesh &&
            NavMesh.SamplePosition(shot.playerStart, out var hit, .8f, NavMesh.AllAreas))
            level.player.Agent.Warp(hit.position);
        else if (!Application.isPlaying) level.player.transform.position = shot.playerStart;
        Vector3 facing = shot.lookAt - shot.playerStart; facing.y = 0;
        if (facing.sqrMagnitude > .01f) level.player.transform.rotation = Quaternion.LookRotation(facing);
        ApplyCamera();
    }

    private void UpdateDoorwayLabels()
    {
        if (doorwayLabels == null) return;
        foreach (var text in doorwayLabels)
        {
            if (text == null) continue;
            Vector3 direction = text.transform.position - level.sceneCamera.transform.position;
            bool occluded = Physics.Raycast(level.sceneCamera.transform.position, direction.normalized, out var hit,
                Mathf.Max(0, direction.magnitude - .35f), level.ClickMask, QueryTriggerInteraction.Ignore);
            text.GetComponent<Renderer>().enabled = !occluded;
        }
    }

    public void ApplyCamera()
    {
        if (level == null || shots == null || selectedShot < 0 || selectedShot >= shots.Length) return;
        var shot = shots[selectedShot];
        var camera = level.sceneCamera;
        camera.orthographic = false;
        camera.fieldOfView = shot.fieldOfView;
        camera.nearClipPlane = .08f;
        camera.transform.SetPositionAndRotation(shot.position, Quaternion.LookRotation(shot.lookAt - shot.position, Vector3.up));
    }

    public void UseFollowCamera()
    {
        if (level == null) return;
        useStudyCamera = false;
        level.SetCameraOverride(false);
        level.sceneCamera.orthographic = baselineOrthographic;
        level.sceneCamera.orthographicSize = baselineSize;
        level.sceneCamera.fieldOfView = baselineFov;
        level.sceneCamera.nearClipPlane = baselineNearClip;
        level.sceneCamera.transform.SetPositionAndRotation(level.player.transform.position + baselineOffset, baselineRotation);
        if (interiorPreview != null) interiorPreview.SetActive(false);
        if (mutedStudyObjects != null) foreach (var item in mutedStudyObjects) if (item != null) item.SetActive(true);
        if (evidenceNumberLabels != null) foreach (var item in evidenceNumberLabels) if (item != null) item.SetActive(true);
        if (doorwayLabels != null) foreach (var text in doorwayLabels) if (text != null) text.GetComponent<Renderer>().enabled = true;
    }

    private void OnDisable()
    {
        if (level != null) level.SetCameraOverride(false);
    }

    private void OnGUI()
    {
        if (level == null || level.PanelOpen) return;
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.box) { fontSize = 14, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            labelStyle.normal.textColor = new Color(.9f, .85f, .7f);
        }
        string current = useStudyCamera ? shots[selectedShot].title : "Mevcut takip kamerası";
        GUI.Box(new Rect((Screen.width - 730) * .5f, 12, 730, 56),
            "KAMERA DENEMESİ / " + current + "\n1: Koridor   2: Olay yerine giriş   3: Delil alanı   0: Takip kamerası", labelStyle);
    }
}
