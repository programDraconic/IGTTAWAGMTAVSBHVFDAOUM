using NUnit.Framework;

public class NishantModifierTests
{
    [Test]
    public void BaseModifier_AddsTwenty()
    {
        StatModifier modifier = new StatModifier();

        float result = modifier.Apply(10f);

        Assert.That(result, Is.EqualTo(30f));
    }

    [Test]
    public void FlatModifier_ThroughBaseReference_AddsFive()
    {
        StatModifier modifier = new FlatModifier();

        float result = modifier.Apply(10f);

        Assert.That(result, Is.EqualTo(15f));
    }

    [Test]
    public void PercentModifier_ThroughBaseReference_AddsTwentyPercent()
    {
        StatModifier modifier = new PercentModifier();

        float result = modifier.Apply(10f);

        Assert.That(result, Is.EqualTo(12f).Within(0.0001f));
    }

    [Test]
    public void PercentModifier_ZeroStaysZero()
    {
        StatModifier modifier = new PercentModifier();

        float result = modifier.Apply(0f);

        Assert.That(result, Is.Zero);
    }

    [Test]
    public void FlatModifier_PreservesFractionalInput()
    {
        StatModifier modifier = new FlatModifier();

        float result = modifier.Apply(2.5f);

        Assert.That(result, Is.EqualTo(7.5f));
    }
}
