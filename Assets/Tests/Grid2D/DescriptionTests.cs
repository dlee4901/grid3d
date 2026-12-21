using NUnit.Framework;
using System.Reflection;

public class DescriptionTests
{
    [Test]
    public void AllDescriptionTokensResolve()
    {
        var issues = new System.Collections.Generic.List<string>();
        foreach (var type in new[] { typeof(NewAbilityConfigs), typeof(NewTerrainConfigs), typeof(NewStatusConfigs) })
        foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
            if (field.GetValue(null) is EffectConfig config) issues.AddRange(Descriptions.Validate(config));
        Assert.IsEmpty(issues, string.Join("\n", issues));
    }

    [Test]
    public void EveryTerrainType_HasATerrainConfigWithDescription()
    {
        foreach (TerrainType terrain in System.Enum.GetValues(typeof(TerrainType)))
        {
            var field = typeof(NewTerrainConfigs).GetField(terrain.ToString(), BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(field, $"NewTerrainConfigs.{terrain} missing");
            var config = (TerrainConfig)field.GetValue(null);
            Assert.AreEqual(terrain.ToString(), config.Id);
            var hasAbilities = config.Abilities is { Count: > 0 };
            Assert.IsTrue(!string.IsNullOrEmpty(config.Description) || hasAbilities, $"{terrain} has no description or abilities");
            if (!hasAbilities) continue;
            foreach (var ability in config.Abilities)
            {
                Assert.IsFalse(string.IsNullOrEmpty(ability.TriggerLabel), $"{terrain} ability missing trigger label");
                Assert.IsFalse(string.IsNullOrEmpty(ability.Description), $"{terrain} ability missing description");
            }
        }
    }
}
