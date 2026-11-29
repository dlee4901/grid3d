using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

public sealed class TooltipContent
{
    public string Title;
    public int? Cooldown;
    public int? Cost;
    public GlyphShape Glyph;
    public string Body;
    public readonly Dictionary<string, TooltipContent> Links = new();
}

public static class TooltipText
{
    private static readonly string BuffedColor = ColorUtility.ToHtmlStringRGB(new Color32(128, 232, 128, 255));
    private static readonly string NerfedColor = ColorUtility.ToHtmlStringRGB(new Color32(255, 128, 112, 255));
    private static readonly string LinkColor = ColorUtility.ToHtmlStringRGB(new Color32(176, 216, 255, 255));
    private static readonly string KindColor = ColorUtility.ToHtmlStringRGB(new Color32(160, 160, 168, 255));
    private const string Separator = "  ·  ";

    public static TooltipContent ForAbility(Ability ability, GridState state, Entity caster)
    {
        var config = ability.Config;
        var content = new TooltipContent
        {
            Title = Title(config),
            Cooldown = ability.IsCastable && config.Cooldown > 1 ? config.Cooldown : null
        };
        if (ability.IsCastable) content.Glyph = GlyphOf(ability);
        var keywords = new List<string>();
        foreach (var keyword in KeywordText.All)
        {
            if ((config.Keywords & keyword) == 0) continue;
            var id = $"kw:{keyword}";
            keywords.Add(Link(id, LinkColor, keyword.ToString()));
            content.Links[id] = new TooltipContent { Title = keyword.ToString(), Body = $"{Kind("Keyword")}\n{KeywordText.Describe(keyword)}" };
        }
        var body = Body(config, state, caster, content);
        content.Body = keywords.Count > 0 ? string.Join(Separator, keywords) + "\n" + body : body;
        return content;
    }

    private static GlyphShape GlyphOf(Ability ability)
    {
        var targeting = ability.Targeting;
        if (targeting == null || TargetingShape.ReachesAnywhere(ability)) return null;
        if (TargetingShape.TryGetArea(targeting, out var cells, out var fromCaster)) return GlyphShape.FromArea(cells, fromCaster);
        return GlyphShape.FromDirections(TargetingShape.DirectionMask(targeting));
    }

    public static TooltipContent ForStatus(Status status, GridState state)
    {
        var content = ForStatusConfig(status.Config, state);
        content.Title = $"{content.Title} {status.Count}";
        return content;
    }

    private static TooltipContent ForStatusConfig(StatusConfig config, GridState state)
    {
        var content = new TooltipContent { Title = Title(config) };
        content.Body = Body(config, state, null, content);
        return content;
    }

    public static TooltipContent ForEntity(Entity entity)
    {
        var content = new TooltipContent { Title = entity.Id, Body = Kind("Unit") };
        if (IdRegistry<EntityConfig>.TryGet(entity.Id, out var config) && config.Cost > 0) content.Cost = config.Cost;
        return content;
    }

    public static TooltipContent ForTerrain(TerrainType terrain, GridState state, int turns, bool captureZone = false)
    {
        IdRegistry<TerrainConfig>.TryGet(terrain.ToString(), out var config);
        var content = new TooltipContent { Title = Title(config) };
        var kind = turns > 0 ? $"{Kind("Terrain")}{Separator}{Kind("Fades in")} {turns} {Kind("turns")}" : Kind("Terrain");
        content.Body = $"{kind}\n{Body(config, state, null, content)}";
        if (captureZone) content.Body += $"\n\n{Kind("Capture Zone")}\n{CaptureRules(state.Definition)}";
        return content;
    }

    private static string CaptureRules(GridDefinition definition)
    {
        var owners = definition.Format.HasTeammates() ? "your team's units" : "your units";
        return $"If only {owners} are in the zone at the start of your turn, you gain a hold. " +
               $"Reach {definition.CaptureTurns} holds in a row to win. " +
               "Any other unit in the zone resets your count.";
    }

    private static TooltipContent TurnBreakdown(int rounds, int players, int turns)
        => new()
        {
            Title = Count(turns, "turn"),
            Body = $"{rounds}  {Plural(rounds, "round")}\n×{players}  {Plural(players, "player")}"
        };

    private static string Count(int count, string noun) => $"{count} {Plural(count, noun)}";

    private static string Plural(int count, string noun) => count == 1 ? noun : noun + "s";

    private static string Title(EffectConfig config) => config.DisplayName ?? config.Id;

    private static string Body(EffectConfig config, GridState state, Entity caster, TooltipContent content)
        => Descriptions.Replace(config.Description, token =>
        {
            if (!Descriptions.TryGetEffect(config, token, out var effect)) return $"{{{token}}}";
            if (effect is TerrainEffect terrainEffect && IdRegistry<TerrainConfig>.TryGet(terrainEffect.Terrain.ToString(), out var terrainConfig))
            {
                var id = $"tr:{terrainConfig.Id}";
                terrainEffect.TryGetValueRange(state, out var turns, out _);
                content.Links[id] = ForTerrain(terrainEffect.Terrain, state, turns);
                var name = Link(id, LinkColor, terrainConfig.DisplayName ?? terrainConfig.Id);
                if (turns <= 0) return name;
                var turnsId = $"val:{token}";
                content.Links[turnsId] = TurnBreakdown(terrainEffect.Rounds, state.Definition.PlayerCount, turns);
                return $"{name} {Link(turnsId, LinkColor, turns.ToString())}";
            }
            if (caster != null && effect is DamageEffect damage && damage.Amount.TryGetConstant(out var baseAmount))
            {
                var roll = DamageBreakdown.ForCaster(state, caster, baseAmount);
                var id = $"val:{token}";
                content.Links[id] = Breakdown(token, roll);
                var color = roll.Amount > baseAmount ? BuffedColor : roll.Amount < baseAmount ? NerfedColor : LinkColor;
                return Link(id, color, roll.Amount.ToString());
            }
            if (!effect.TryGetValueRange(state, out var min, out var max)) return $"{{{token}}}";
            var value = min == max ? min.ToString() : $"{min}–{max}";
            if (effect is StatusEffect statusEffect && IdRegistry<StatusConfig>.TryGet(statusEffect.Status, out var statusConfig))
            {
                var id = $"st:{statusConfig.Id}";
                content.Links[id] = ForStatusConfig(statusConfig, state);
                return Link(id, LinkColor, $"{value} {statusConfig.DisplayName ?? statusConfig.Id}");
            }
            return value;
        });

    private static TooltipContent Breakdown(string token, DamageRoll roll)
    {
        var lines = new List<string> { $"{roll.BaseAmount}  base" };
        foreach (var (source, delta) in roll.Modifiers)
            lines.Add($"{(delta >= 0 ? $"+{delta}" : delta.ToString())}  {SourceName(source)}");
        return new TooltipContent { Title = $"{Humanize(token)} {roll.Amount}", Body = string.Join("\n", lines) };
    }

    private static string SourceName(string id)
    {
        if (id == null) return "Other";
        if (IdRegistry<StatusConfig>.TryGet(id, out var status)) return status.DisplayName ?? status.Id;
        if (IdRegistry<AbilityConfig>.TryGet(id, out var ability)) return ability.DisplayName ?? ability.Id;
        return id;
    }

    private static string Humanize(string token) => Regex.Replace(token, "(?<=[a-z])(?=[A-Z])", " ");

    private static string Kind(string text) => $"<color=#{KindColor}>{text}</color>";


    private static string Link(string id, string color, string text) => $"<link=\"{id}\"><color=#{color}>{text}</color></link>";
}
