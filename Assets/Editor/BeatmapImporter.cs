using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

// Nacte beatmapu z JSON (Assets/Editor/Beatmapy) do Timeline editoru: vytvori Timeline
// s audio stopou a HitNoteTrack, asset Song, prepne na ne BeatmapBaker a zapece noty.
// Pak se da mapa normalne upravovat na Timeline a znovu zapect (GDD 6).
public static class BeatmapImporter
{
    private const string Slozka = "Assets/Editor/Beatmapy";
    private const double DelkaKruhu = 0.4; // delka klipu hit circle na Timeline

    private class Mapa
    {
        public string nazev;
        public string songId;
        public float bpm;
        public float offset;
        public string audio;     // cesty k assetum
        public string song;
        public string timeline;
        public string predmet;
        public float approachRate;
        public List<Nota> noty;
    }

    private class Nota
    {
        public double cas;       // v sekundach od zacatku skladby
        public float x;          // od stredu SpawnArea
        public float y;
        public float delka;      // jen slider, 0 = hit circle
        public List<float[]> body; // jen slider, posun od hlavy
        public int otocky;       // jen slider, kolikrat se kulicka otoci (nemusi byt v JSON)
    }

    [MenuItem("Tools/Importovat beatmapu z JSON")]
    private static void Importovat()
    {
        string cesta = EditorUtility.OpenFilePanel("Beatmapa", Slozka, "json");
        if (string.IsNullOrEmpty(cesta))
            return;

        Mapa mapa = JsonConvert.DeserializeObject<Mapa>(File.ReadAllText(cesta));

        var baker = Object.FindAnyObjectByType<BeatmapBaker>();
        var director = baker != null ? baker.GetComponent<PlayableDirector>() : null;
        if (director == null)
        {
            Debug.LogError("BeatmapImporter: ve scéně chybí BeatmapBaker s PlayableDirector. Otevři SampleScene.");
            return;
        }

        var audio = AssetDatabase.LoadAssetAtPath<AudioClip>(mapa.audio);
        if (audio == null)
        {
            Debug.LogError($"BeatmapImporter: chybí skladba {mapa.audio}.");
            return;
        }

        // rucni upravy na existujici Timeline neprepsat bez zeptani
        if (AssetDatabase.LoadAssetAtPath<TimelineAsset>(mapa.timeline) != null)
        {
            if (!EditorUtility.DisplayDialog("Beatmapa už existuje",
                    $"{mapa.timeline} už existuje. Přepsat ji? Ruční úpravy se ztratí.", "Přepsat", "Zrušit"))
                return;
            AssetDatabase.DeleteAsset(mapa.timeline);
        }

        TimelineAsset timeline = VytvorTimeline(mapa, audio, out AudioTrack audioTrack);
        Song song = VytvorSong(mapa, audio);

        // prepnout editor ve scene na novou mapu
        Undo.RecordObject(baker, "Import beatmapy");
        Undo.RecordObject(director, "Import beatmapy");
        baker.targetSong = song;
        director.playableAsset = timeline;
        var smithing = Object.FindAnyObjectByType<SmithingManager>();
        if (smithing != null)
            director.SetGenericBinding(audioTrack, smithing.AuSource);
        EditorUtility.SetDirty(baker);
        EditorUtility.SetDirty(director);
        EditorSceneManager.MarkSceneDirty(baker.gameObject.scene);

        BeatmapBakerTools.Bake(baker);

        // pridat skladbu predmetu
        var predmet = AssetDatabase.LoadAssetAtPath<ItemData>(mapa.predmet);
        if (predmet == null)
        {
            Debug.LogWarning($"BeatmapImporter: předmět {mapa.predmet} nenalezen, přidej skladbu do jeho songs ručně.");
        }
        else if (!predmet.songs.Contains(song))
        {
            predmet.songs.Add(song);
            EditorUtility.SetDirty(predmet);
        }

        AssetDatabase.SaveAssets();
        Selection.activeGameObject = baker.gameObject; // Timeline okno ukaze novou mapu
        Debug.Log($"BeatmapImporter: '{mapa.nazev}' naimportována, {mapa.noty.Count} not. Ulož scénu (Ctrl+S).");
    }

    private static TimelineAsset VytvorTimeline(Mapa mapa, AudioClip audio, out AudioTrack audioTrack)
    {
        var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
        AssetDatabase.CreateAsset(timeline, mapa.timeline); // nejdriv asset, stopy a klipy se ukladaji do nej

        audioTrack = timeline.CreateTrack<AudioTrack>(null, "Audio Track");
        TimelineClip zvuk = audioTrack.CreateClip(audio);
        zvuk.start = 0;
        zvuk.duration = audio.length;

        var track = timeline.CreateTrack<HitNoteTrack>(null, "Hit Note Track");
        for (int i = 0; i < mapa.noty.Count; i++)
        {
            Nota n = mapa.noty[i];
            bool slider = n.delka > 0f;

            TimelineClip clip = track.CreateClip<HitNoteClip>();
            var nota = (HitNoteClip)clip.asset;
            nota.position = new Vector2(n.x, n.y);
            nota.approachRate = mapa.approachRate;
            nota.hitObjectType = slider ? Song.HitType.Slider : Song.HitType.Circle;
            if (slider)
            {
                nota.sliderDuration = n.delka;
                nota.sliderRepeats = Mathf.Max(0, n.otocky);
                foreach (float[] b in n.body)
                    nota.sliderPoints.Add(new Vector2(b[0], b[1]));
            }

            // klipy se na stope nesmi prekryvat, u pulek dob je klip kruhu kratsi
            double doDalsi = i + 1 < mapa.noty.Count ? mapa.noty[i + 1].cas - n.cas : DelkaKruhu;
            clip.start = n.cas;
            clip.duration = slider ? nota.sliderDuration : System.Math.Min(DelkaKruhu, doDalsi);
            clip.displayName = slider ? $"Slider {i}" : $"Kruh {i}";
            EditorUtility.SetDirty(nota);
        }

        EditorUtility.SetDirty(track);
        EditorUtility.SetDirty(timeline);
        return timeline;
    }

    private static Song VytvorSong(Mapa mapa, AudioClip audio)
    {
        var song = AssetDatabase.LoadAssetAtPath<Song>(mapa.song);
        if (song == null)
        {
            song = ScriptableObject.CreateInstance<Song>();
            AssetDatabase.CreateAsset(song, mapa.song);
        }

        song.songTitle = mapa.nazev;
        song.songId = mapa.songId;
        song.audioClip = audio;
        song.bpm = mapa.bpm;
        song.offset = mapa.offset;
        EditorUtility.SetDirty(song);
        return song;
    }
}
