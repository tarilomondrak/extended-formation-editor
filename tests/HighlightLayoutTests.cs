using System;
using ExtendedFormationEditor.Core.Plot;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class HighlightLayoutTests
{
    private const float TolerancePixels = 0.001f;

    [TestCase(30, -40, 50, 60, -80)]
    [TestCase(-30, 40, 50, -60, 80)]
    [TestCase(0, -100, 100, 0, -100)]
    [TestCase(150, 0, 150, 100, 0)]
    [TestCase(0, 0, 0, 0, 0)]
    public void RingTracksMarkerWhileSpokeEndsAtBoundary(
        float right, float down, float expectedRadius, float expectedRight, float expectedDown)
    {
        var layout = new HighlightLayout(right, down, 100, 180, 160);

        Assert.That(layout.RingRadius, Is.EqualTo(expectedRadius).Within(TolerancePixels));
        Assert.That(layout.SpokeRight, Is.EqualTo(expectedRight).Within(TolerancePixels));
        Assert.That(layout.SpokeDown, Is.EqualTo(expectedDown).Within(TolerancePixels));
    }

    [TestCase(75)]
    [TestCase(150)]
    [TestCase(400)]
    public void LabelStaysOutsideCircleAndInsideCanvasAtEveryBearing(float radius)
    {
        // Tightest canvas that fits the plot, principal spokes and cardinal labels.
        float halfWidth = radius + 71;
        float halfHeight = radius + 35;
        for (int bearing = 0; bearing < 360; bearing++)
        {
            var (right, down) = PlotProjection.BearingOffset(bearing, radius / 2);
            var layout = new HighlightLayout(
                (float)right, (float)down, radius, halfWidth, halfHeight);
            float left = layout.LabelLeft;
            float top = layout.LabelTop;
            float rightEdge = left + HighlightLayout.LabelWidth;
            float bottom = top + HighlightLayout.LabelHeight;

            Assert.That(left, Is.GreaterThanOrEqualTo(-halfWidth));
            Assert.That(top, Is.GreaterThanOrEqualTo(-halfHeight));
            Assert.That(rightEdge, Is.LessThanOrEqualTo(halfWidth));
            Assert.That(bottom, Is.LessThanOrEqualTo(halfHeight));

            float nearestX = Math.Clamp(0, left, rightEdge);
            float nearestY = Math.Clamp(0, top, bottom);
            double distance = Math.Sqrt(nearestX * nearestX + nearestY * nearestY);
            Assert.That(distance, Is.GreaterThanOrEqualTo(radius), $"Bearing: {bearing}");
        }
    }

    [Test]
    public void OnlyTheIntersectingRangeLabelIsObscured()
    {
        var east = new HighlightLayout(40, 0, 100, 171, 135);
        var north = new HighlightLayout(0, -40, 100, 171, 135);

        Assert.That(east.Overlaps(109, -10, 62, 20), Is.True);
        Assert.That(east.Overlaps(-31, -129, 62, 20), Is.False);
        Assert.That(north.Overlaps(109, -10, 62, 20), Is.False);
        Assert.That(north.Overlaps(-31, -129, 62, 20), Is.True);
    }
}
