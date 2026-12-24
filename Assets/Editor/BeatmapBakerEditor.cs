using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[CustomEditor(typeof(BeatmapBaker))]
public class BeatmapBakerInspector : Editor
{
    //Nastaveni GUI tlacitka, song and shi
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector(); //klasikaEditor
        EditorGUILayout.Space();

        if (GUILayout.Button("Bake Timeline", GUILayout.Height(20), GUILayout.Width(225)))
        {
            BeatmapBakerBakerTarget((BeatmapBaker)target);
        }
    }

    //bake a pretty cake dont you dare be lazy the cake will end up hazy
    private void BeatmapBakerBakerTarget(BeatmapBaker baker)
    {
        BeatmapBakerTools.Bake(baker);
    }
}

[InitializeOnLoad]
public static class BeatmapBakerTools
{
    private struct Entry
    {
        public HitNoteClip note;
        public float start;
        public float duration; // u slideru = sliderDuration z klipu
    }

    static BeatmapBakerTools()
    {
        SceneView.duringSceneGui += OnScene; //potrebny aby fungovalo ve scene (podobny eventum jenom ve scene a ne ve hre)
    }

    private static List<Entry> Collect(PlayableDirector director)
    {
        var list = new List<Entry>();

        TimelineAsset timeline = director.playableAsset as TimelineAsset;

        foreach (var track in timeline.GetOutputTracks())
        {
            if (!(track is HitNoteTrack))
            {
                continue;
            }

            foreach (var clip in track.GetClips())
            {
                if (clip.asset is HitNoteClip n)
                {
                    // delka slideru je pole sliderDuration, klip na Timeline se mu prizpusobi
                    if (n.hitObjectType == Song.HitType.Slider && System.Math.Abs(clip.duration - n.sliderDuration) > 0.0001)
                    {
                        clip.duration = n.sliderDuration;
                        EditorUtility.SetDirty(timeline);
                    }

                    float delka = n.hitObjectType == Song.HitType.Slider ? n.sliderDuration : 0f;
                    list.Add(new Entry { note = n, start = (float)clip.start, duration = delka });
                }
            }
        }

        list.Sort((a, b) => a.start.CompareTo(b.start));
        return list;
    }

    private static void OnScene(SceneView sv)
    {
        var baker = Object.FindAnyObjectByType<BeatmapBaker>();

        var director = baker.GetComponent<PlayableDirector>();
        var notes = Collect(director);
        float now = (float)director.time;

        RectTransform area = baker.spawnArea;
        Vector2 center = area.rect.center;
        float radius = 50f * area.lossyScale.x;

        for (int i = 0; i < notes.Count; i++)
        {
            var n = notes[i].note;
            float start = notes[i].start;
            Vector3 world = area.TransformPoint((Vector3)(center + n.position));

            bool isSlider = n.hitObjectType == Song.HitType.Slider;
            float konec = isSlider ? start + notes[i].duration : start;
            bool active = now >= (start - n.approachRate - 0.001f) && now <= (konec + 0.25f);

            if (!active)
            {
                Handles.color = new Color(0f, 0f, 0f, 0f);
                continue;
            }

            Handles.color = new Color(0f, 1f, 1f, 0.35f);
            Handles.DrawSolidDisc(world, Vector3.forward, radius);

            Handles.color = Color.cyan;
            EditorGUI.BeginChangeCheck();
            Vector3 moved = Handles.FreeMoveHandle(world, radius, Vector3.zero, Handles.CircleHandleCap);

            var style = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14
            };
            style.normal.textColor = Color.white;
            Handles.Label(world, i.ToString(), style);

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(n, "Posun noty");
                Vector3 local = area.InverseTransformPoint(moved);
                n.position = new Vector2(
                    Mathf.Round(local.x - center.x),
                    Mathf.Round(local.y - center.y));
                EditorUtility.SetDirty(n);
            }

            if (isSlider)
                DrawSlider(n, area, center, radius, i);
        }
    }

    // draha slideru: body jsou posun od hlavy, v souradnicich SpawnArea
    private static void DrawSlider(HitNoteClip n, RectTransform area, Vector2 center, float radius, int index)
    {
        var world = new List<Vector3> { area.TransformPoint((Vector3)(center + n.position)) };
        foreach (var p in n.sliderPoints)
            world.Add(area.TransformPoint((Vector3)(center + n.position + p)));

        Handles.color = new Color(1f, 0.6f, 0f, 0.8f);
        Handles.DrawAAPolyLine(6f, world.ToArray());

        for (int k = 0; k < n.sliderPoints.Count; k++)
        {
            Handles.color = new Color(1f, 0.6f, 0f, 1f);
            EditorGUI.BeginChangeCheck();
            Vector3 moved = Handles.FreeMoveHandle(world[k + 1], radius * 0.4f, Vector3.zero, Handles.RectangleHandleCap);
            // u posledniho bodu ukazat i pocet otocek
            bool posledni = k == n.sliderPoints.Count - 1;
            string otocky = posledni && n.sliderRepeats > 0 ? $" (otočky: {n.sliderRepeats})" : "";
            Handles.Label(world[k + 1], $"{index}.{k + 1}{otocky}", EditorStyles.boldLabel);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(n, "Posun bodu slideru");
                Vector3 local = area.InverseTransformPoint(moved);
                n.sliderPoints[k] = new Vector2(
                    Mathf.Round(local.x - center.x - n.position.x),
                    Mathf.Round(local.y - center.y - n.position.y));
                EditorUtility.SetDirty(n);
            }
        }
    }

    public static void Bake(BeatmapBaker baker)
    {
        if (baker.targetSong == null)
        {
            Debug.LogError("BeatmapBaker: chybí Target Song.");
            return;
        }

        var director = baker.GetComponent<PlayableDirector>();
        if (director == null)
        {
            Debug.LogError("BeatmapBaker: Chybí PlayableDirector.");
            return;
        }

        TimelineAsset timeline = director.playableAsset as TimelineAsset;
        if (timeline == null)
        {
            Debug.LogError("BeatmapBaker: PlayableDirector nemá Timeline asset.");
            return;
        }

        Song song = baker.targetSong;

        song.hitObjects.Clear();
        foreach (var e in Collect(director))
        {
            bool isSlider = e.note.hitObjectType == Song.HitType.Slider;
            song.hitObjects.Add(new Song.HitObjectData
            {
                type = e.note.hitObjectType,
                timeInSong = e.start,
                ApproachRate = e.note.approachRate,
                position = e.note.position,
                sliderPoints = isSlider ? new List<Vector2>(e.note.sliderPoints) : new List<Vector2>(),
                sliderDuration = isSlider ? e.duration : 0f,
                sliderRepeats = isSlider ? Mathf.Max(0, e.note.sliderRepeats) : 0
            });
        }

        foreach (var track in timeline.GetOutputTracks())
        {

            foreach (var clip in track.GetClips())
            {
                if (clip.asset is AudioPlayableAsset ap)
                {
                    song.audioClip = ap.clip;
                    if (clip.start > 0.0001)
                    {
                        Debug.LogWarning("BeatmapBaker: audio klip na Timeline nezačíná v čase 0, noty budou posunuté.");
                    }
                    goto audioDone;
                }
            }
        }
    audioDone:

        EditorUtility.SetDirty(song);
        AssetDatabase.SaveAssets();
        Debug.Log($"BeatmapBaker: zapsáno {song.hitObjects.Count} not do '{song.name}'.");
    }
}