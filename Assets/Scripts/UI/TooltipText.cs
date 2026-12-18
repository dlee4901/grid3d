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
    private static string BuffedColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipBuffed : new Color(128f / 255f, 232f / 255f, 128f / 255f, 1f));
    private static string NerfedColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipNerfed : new Color(1f, 128f / 255f, 112f / 255f, 1f));
    private static string LinkColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipLink : new Color(176f / 255f, 216f / 255f, 1f, 1f));
    private static string KindColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipKind : new Color(160f / 255f, 160f / 255f, 168f / 255f, 1f));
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
            keywords.Add(KeywordLink(keyword, content));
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
        var signed = status.Config.Counter == StatusCounter.Signed;
        if (signed)
        {
            var countText = status.Count > 0 ? $"+{status.Count}" : status.Count.ToString();
            content.Title = $"{content.Title} {countText}";
        }
        else if (status.Count > 0) content.Title = $"{content.Title} {status.Count}";
        if (status.Config.Param == StatusParam.SourceUid)
        {
            var source = state.GetEntityByUid(status.Param);
            if (source != null) content.Body = $"{Kind($"From {DisplayNames.Of(source)}")}\n{content.Body}";
        }
        if (status.Config.ExpireAfterTriggered && status.Param != 0)
            content.Body = $"{Kind("Active — clears at end of turn")}\n{content.Body}";
        if (status.Auras.Count > 0)
        {
            var lines = new List<string>();
            if (status.Base != 0)
                lines.Add($"{(status.Base > 0 ? $"+{status.Base}" : status.Base.ToString())}  Base");
            foreach (var (source, delta) in status.Auras)
                lines.Add($"{(delta >= 0 ? $"+{delta}" : delta.ToString())}  {SourceName(source)}");
            content.Body = $"{string.Join("\n", lines)}\n\n{content.Body}";
        }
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
        var content = new TooltipContent { Title = DisplayNames.Of(entity), Body = Kind("Unit") };
        if (IdRegistry<EntityConfig>.TryGet(entity.Id, out var config) && config.Cost > 0) content.Cost = config.Cost;
        return content;
    }

    public static TooltipContent ForTerrain(TerrainType terrain, GridState state, int turns, bool captureZone = false)
    {
        IdRegistry<TerrainConfig>.TryGet(terrain.ToString(), out var config);
        var title = config != null ? Title(config) : Humanize(terrain.ToString());
        var content = new TooltipContent { Title = title };
        var kind = turns > 0 ? $"{Kind("Terrain")}{Separator}{Kind("Fades in")} {turns} {Kind("turns")}" : Kind("Terrain");
        var body = config != null ? Body(config, state, null, content) : "";
        content.Body = string.IsNullOrEmpty(body) ? kind : $"{kind}\n{body}";
        if (captureZone) content.Body += $"\n\n{Kind("Capture Zone")}\n{CaptureRules(state.Definition, content)}";
        return content;
    }

    private static string CaptureRules(GridDefinition definition, TooltipContent content)
    {
        if (definition.HasPlayerCaptures)
            return "Land any unit on the opposing player's capture square to win.";
        var owners = definition.Format.HasTeammates() ? "your team's units" : "your units";
        var lead = KeywordLink(Keyword.Lead, content);
        return $"If only {owners} are in the zone at the start of your turn, you gain a hold. " +
               $"Reach {definition.CaptureTurns} holds in a row to win. " +
               "Any other unit in the zone resets your count.\n" +
               $"At the end of your turn, your units in the zone {lead} in priority order.";
    }

    private static string KeywordLink(Keyword keyword, TooltipContent content)
    {
        var id = $"kw:{keyword}";
        content.Links[id] = new TooltipContent
        {
            Title = keyword.ToString(),
            Body = $"{Kind("Keyword")}\n{KeywordText.Describe(keyword)}"
        };
        return Link(id, LinkColor, keyword.ToString());
    }

    private static string Title(EffectConfig config) => DisplayNames.Of(config);

    private static string Body(EffectConfig config, GridState state, Entity caster, TooltipContent content)
    {
        if (config == null || string.IsNullOrEmpty(config.Description)) return "";
        return Descriptions.Replace(config.Description, token =>
        {
            if (!Descriptions.TryGetEffect(config, token, out var effect)) return $"{{{token}}}";
            if (effect is TerrainEffect terrainEffect && IdRegistry<TerrainConfig>.TryGet(terrainEffect.Terrain.ToString(), out var terrainConfig))
            {
                var id = $"tr:{terrainConfig.Id}";
                terrainEffect.TryGetValueRange(state, out var turns, out _);
                content.Links[id] = ForTerrain(terrainEffect.Terrain, state, turns);
                return Link(id, LinkColor, DisplayNames.Of(terrainConfig));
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
                var label = DisplayNames.Of(statusConfig);
                var text = min == 0 && max == 0 ? label : $"{value} {label}";
                return Link(id, LinkColor, text);
            }
            return value;
        });
    }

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
        if (IdRegistry<StatusConfig>.TryGet(id, out var status)) return DisplayNames.Of(status);
        if (IdRegistry<AbilityConfig>.TryGet(id, out var ability)) return DisplayNames.Of(ability);
        return id;
    }

    private static string Humanize(string token) => Regex.Replace(token, "(?<=[a-z])(?=[A-Z])", " ");

    private static string Kind(string text) => $"<color=#{KindColor}>{text}</color>";


    private static string Link(string id, string color, string text) => $"<link=\"{id}\"><color=#{color}>{text}</color></link>";
}
