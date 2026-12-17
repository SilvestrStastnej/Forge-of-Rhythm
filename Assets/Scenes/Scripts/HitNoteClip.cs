using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public class HitNoteClip : PlayableAsset, ITimelineClipAsset
{
    public Vector2 position;
    [Min(0.05f)] public float approachRate = 1f;
    public Song.HitType hitObjectType;

    // jen pro slider
    public List<Vector2> sliderPoints = new List<Vector2>();
    [Min(0.1f)] public float sliderDuration = 1f;

    public ClipCaps clipCaps => ClipCaps.None;

    // slider bude v Timeline delší, podle své délky
    public override double duration => hitObjectType == Song.HitType.Slider ? sliderDuration : 0.4;

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        return ScriptPlayable<HitNoteBehaviour>.Create(graph);
    }
}

public class HitNoteBehaviour : PlayableBehaviour
{
}