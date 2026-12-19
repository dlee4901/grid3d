using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

public enum TooltipTagKind
{
    Trigger,
    Passive,
    Move,
    Keyword,
    Cooldown,
    Delay
}

public readonly struct TooltipTag
{
    public string Label { get; }
    public string LinkId { get; }
    public TooltipTagKind Kind { get; }

    public TooltipTag(string label, string linkId, TooltipTagKind kind)
    {
        Label = label;
        LinkId = linkId;
        Kind = kind;
    }
}

public sealed class TooltipContent
{
    public string Title;
    public TooltipTagKind? TitleIcon;
    public int? Cost;
    public readonly List<TooltipTag> Tags = new();
    public readonly List<GlyphShape> Shapes = new();
    public string Body;
    public readonly Dictionary<string, TooltipContent> Links = new();
}

public static class TooltipText
{
    private static string BuffedColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipBuffed : new Color(128f / 255f, 232f / 255f, 128f / 255f, 1f));
    private static string NerfedColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipNerfed : new Color(1f, 128f / 255f, 112f / 255f, 1f));
    private static string LinkColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipLink : new Color(176f / 255f, 216f / 255f, 1f, 1f));
    private static string KindColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipKind : new Color(160f / 255f, 160f / 255f, 168f / 255f, 1f));

    public static TooltipContent ForAbility(Ability ability, GridState state, Entity caster)
    {
        var config = ability.Config;
        var content = new TooltipContent
        {
            Title = Title(config)
        };

        AddTriggerTag(ability, content);

        if (config.Cooldown > 0)
        {
            content.Links["tm:cd"] = new TooltipContent
            {
                Title = $"Cooldown {config.Cooldown}",
                TitleIcon = TooltipTagKind.Cooldown,
                Body = $"{Kind("Timing")}\nAfter firing, waits {TurnsLabel(config.Cooldown)} before it can trigger again."
            };
            content.Tags.Add(new TooltipTag(config.Cooldown.ToString(), "tm:cd", TooltipTagKind.Cooldown));
        }

        if (config.Windup > 0)
        {
            content.Links["tm:delay"] = new TooltipContent
            {
                Title = $"Delay {config.Windup}",
                TitleIcon = TooltipTagKind.Delay,
                Body = $"{Kind("Timing")}\nTelegraphs its area when triggered and fires after {TurnsLabel(config.Windup)}."
            };
            content.Tags.Add(new TooltipTag(config.Windup.ToString(), "tm:delay", TooltipTagKind.Delay));
        }

        foreach (var keyword in KeywordText.All)
        {
            if ((config.Keywords & keyword) == 0) continue;
            var id = $"kw:{keyword}";
            content.Links[id] = new TooltipContent
            {
                Title = keyword.ToString(),
                Body = $"{Kind("Keyword")}\n{KeywordText.Describe(keyword)}"
            };
            content.Tags.Add(new TooltipTag(keyword.ToString(), id, TooltipTagKind.Keyword));
        }

        var panels = TargetingShape.BuildPanels(ability);
        for (var i = 0; i < panels.Count; i++)
        {
            content.Shapes.Add(GlyphShape.FromPanel(panels[i]));
        }

        content.Body = Body(config, state, caster, content);
        return content;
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

    public static TooltipContent ForTerrain(TerrainType terrain, GridState state, bool captureZone = false)
    {
        IdRegistry<TerrainConfig>.TryGet(terrain.ToString(), out var config);
        var title = config != null ? Title(config) : Humanize(terrain.ToString());
        var content = new TooltipContent { Title = title };
        var kind = Kind("Terrain");
        var body = config != null ? Body(config, state, null, content) : "";
        content.Body = string.IsNullOrEmpty(body) ? kind : $"{kind}\n{body}";
        if (captureZone) content.Body += $"\n\n{Kind("Capture Zone")}\n{CaptureRules(state.Definition, content)}";
        return content;
    }

    private static void AddTriggerTag(Ability ability, TooltipContent content)
    {
        if (ability.Targeting != null)
        {
            RegisterTrigger("move", "Move", "Action", "Player-targeted movement ability.", TooltipTagKind.Move, content);
            return;
        }

        if (ability.Trigger != null)
        {
            switch (ability.Trigger.On)
            {
                case GameEvent.Summoned:
                    RegisterTrigger("summon", "On Summon", "Trigger", "Triggers immediately when this unit is placed on the board.", TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.Moved:
                    RegisterTrigger("moved", "On Move", "Trigger", "Triggers after this unit finishes a voluntary move. Disabled while in Water.", TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.TurnStart:
                    RegisterTrigger("turnstart", "On Turn Start", "Trigger", "Triggers at the start of your turn in priority order.", TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.TurnEnd:
                    RegisterTrigger("turnend", "On Turn End", "Trigger", "Triggers at the end of your turn in priority order.", TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.Died:
                    RegisterTrigger("death", "On Death", "Trigger", "Triggers when this unit dies.", TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.DamageTaken:
                    RegisterTrigger("damaged", "On Damaged", "Trigger", "Triggers when this unit takes damage.", TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.DamageDealt:
                    RegisterTrigger("hit", "On Hit", "Trigger", "Triggers when this unit deals damage.", TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.GameStart:
                    RegisterTrigger("gamestart", "On Game Start", "Trigger", "Triggers at the start of the match.", TooltipTagKind.Trigger, content);
                    return;
            }
        }

        if (ability.Config.Reactions is { Count: > 0 })
        {
            foreach (var reaction in ability.Config.Reactions)
            {
                if (reaction.Trigger == null) continue;
                if (reaction.Trigger.On == GameEvent.Died && reaction.Trigger.Subject != Occupant.Self)
                {
                    RegisterTrigger("kill", "On Kill", "Trigger", "Triggers when this unit kills another unit.", TooltipTagKind.Trigger, content);
                    return;
                }
            }
        }

        RegisterTrigger("passive", "Passive", "Trigger", "Always active while this unit is on the board.", TooltipTagKind.Passive, content);
    }

    private static void RegisterTrigger(string key, string label, string kind, string description, TooltipTagKind tagKind, TooltipContent content)
    {
        var id = $"tr:{key}";
        content.Links[id] = new TooltipContent
        {
            Title = label,
            Body = $"{Kind(kind)}\n{description}"
        };
        content.Tags.Add(new TooltipTag(label, id, tagKind));
    }

    private static string TurnsLabel(int count)
    {
        return count == 1 ? "1 of your turns" : $"{count} of your turns";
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
