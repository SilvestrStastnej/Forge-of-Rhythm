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
                    list.Add(new Entry { note = n, start = (float)clip.start });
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

            bool active = now >= (start - n.approachRate - 0.001f) && now <= (start + 0.25f);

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
                Vector3 local = area.InverseTransformPoint(moved);
                n.position = new Vector2(
                    Mathf.Round(local.x - center.x),
                    Mathf.Round(local.y - center.y));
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
            song.hitObjects.Add(new Song.HitObjectData
            {
                timeInSong = e.start,
                ApproachRate = e.note.approachRate,
                position = e.note.position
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