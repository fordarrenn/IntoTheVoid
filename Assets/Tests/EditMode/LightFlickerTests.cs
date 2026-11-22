using NUnit.Framework;

public sealed class LightFlickerTests
{
    [Test]
    public void SteadyModeReturnsFullIntensity()
    {
        var settings = new LightFlicker.Settings
        {
            mode = LightFlicker.Mode.Steady,
            minMultiplier = 0.2f,
            maxMultiplier = 0.4f,
            speed = 1f,
            seed = 123
        };

        Assert.That(LightFlicker.Evaluate(settings, 12.34f), Is.EqualTo(1f));
    }

    [Test]
    public void FlickerModeStaysWithinConfiguredBounds()
    {
        var settings = new LightFlicker.Settings
        {
            mode = LightFlicker.Mode.Flicker,
            minMultiplier = 0.2f,
            maxMultiplier = 0.4f,
            speed = 1f,
            seed = 123
        };

        for (int i = 0; i < 200; i++)
        {
            float value = LightFlicker.Evaluate(settings, i * 0.05f);
            Assert.That(value, Is.InRange(settings.minMultiplier, settings.maxMultiplier));
        }
    }

    [Test]
    public void FlickerModeVariesOverTime()
    {
        var settings = new LightFlicker.Settings
        {
            mode = LightFlicker.Mode.Flicker,
            minMultiplier = 0.2f,
            maxMultiplier = 0.4f,
            speed = 1f,
            seed = 123
        };

        float first = LightFlicker.Evaluate(settings, 0f);
        bool varied = false;

        for (int i = 1; i < 100; i++)
        {
            if (LightFlicker.Evaluate(settings, i * 0.1f) != first)
            {
                varied = true;
                break;
            }
        }

        Assert.That(varied, Is.True);
    }

    [Test]
    public void SameSeedAndTimeAreDeterministic()
    {
        var settings = new LightFlicker.Settings
        {
            mode = LightFlicker.Mode.Flicker,
            minMultiplier = 0.2f,
            maxMultiplier = 0.4f,
            speed = 1f,
            seed = 123
        };

        Assert.That(
            LightFlicker.Evaluate(settings, 3.7f),
            Is.EqualTo(LightFlicker.Evaluate(settings, 3.7f)));
    }

    [Test]
    public void DifferentSeedsDiverge()
    {
        var first = new LightFlicker.Settings
        {
            mode = LightFlicker.Mode.Flicker,
            minMultiplier = 0.2f,
            maxMultiplier = 0.4f,
            speed = 1f,
            seed = 1
        };

        var second = first;
        second.seed = 2;

        Assert.That(
            LightFlicker.Evaluate(first, 1.23f),
            Is.Not.EqualTo(LightFlicker.Evaluate(second, 1.23f)));
    }
}
