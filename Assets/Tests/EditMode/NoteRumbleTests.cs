using New_Scripts.Audio;
using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

public class NoteRumbleTests
{
    private static RumbleProfile Thump() => new RumbleProfile
    {
        duration = 0.1f,
        leftMotorCurve = AnimationCurve.Linear(0f, 0.6f, 1f, 0f),
        rightMotorCurve = AnimationCurve.Linear(0f, 0.35f, 1f, 0f),
    };

    private static float Left(RumbleProfile p, float seconds) => p.leftMotorCurve.Evaluate(seconds / p.duration);
    private static float Right(RumbleProfile p, float seconds) => p.rightMotorCurve.Evaluate(seconds / p.duration);

    [Test]
    public void Envelope_PeaksAtOneAndFollowsLoudness()
    {
        var samples = new float[200];
        for (int i = 0; i < samples.Length; i++) samples[i] = i < 90 ? 0.5f : 0.25f;

        AnimationCurve envelope = NoteRumble.Envelope(samples, 1000);

        Assert.AreEqual(1f, envelope.Evaluate(0f), 0.001f);
        Assert.AreEqual(0.5f, envelope.Evaluate(0.15f), 0.001f);
    }

    [Test]
    public void Envelope_SilenceIsEmpty()
    {
        Assert.AreEqual(0, NoteRumble.Envelope(new float[100], 1000).length);
    }

    [Test]
    public void Compose_NoEnvelope_ReturnsThump()
    {
        RumbleProfile result = NoteRumble.Compose(Thump(), null, 1f, 80, 0.2f, 0.5f);

        Assert.AreEqual(0.1f, result.duration);
    }

    [Test]
    public void Compose_KeepsThumpThenPlaysTailAndEndsSilent()
    {
        AnimationCurve flat = AnimationCurve.Constant(0f, 1.2f, 1f);

        RumbleProfile result = NoteRumble.Compose(Thump(), flat, 1f, 80, 0.2f, 0.5f);

        Assert.AreEqual(0.5f, result.duration, 0.001f);
        Assert.AreEqual(0.6f, Left(result, 0f), 0.001f);
        Assert.Greater(Left(result, 0.2f), 0f);
        Assert.LessOrEqual(Left(result, 0.2f), 0.2f);
        Assert.AreEqual(0f, Left(result, 0.5f), 0.001f);
    }

    [Test]
    public void Compose_LowNoteFavoursLeft_HighNoteFavoursRight()
    {
        AnimationCurve flat = AnimationCurve.Constant(0f, 1.2f, 1f);

        RumbleProfile low = NoteRumble.Compose(Thump(), flat, 1f, 69, 0.2f, 0.5f);
        RumbleProfile high = NoteRumble.Compose(Thump(), flat, 1f, 91, 0.2f, 0.5f);

        Assert.Greater(Left(low, 0.2f), Right(low, 0.2f));
        Assert.Greater(Right(high, 0.2f), Left(high, 0.2f));
    }

    [Test]
    public void Compose_PitchedUpClipEndsEarlier()
    {
        AnimationCurve shortClip = AnimationCurve.Constant(0f, 0.4f, 1f);

        RumbleProfile result = NoteRumble.Compose(Thump(), shortClip, 2f, 80, 0.2f, 0.5f);

        Assert.AreEqual(0f, Left(result, 0.3f), 0.001f);
    }
}
