using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

public enum TooltipTagKind
{
    Trigger,
    Passive,
    State,
    Move,
    Targeting,
    Keyword,
    Cooldown,
    Delay
}

public enum EffectPillKind
{
    Damage,
    Push,
    Pull,
    Status,
    StatBuff,
    Summon,
    Draw,
    Kill,
    Bounce,
    Terrain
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

public readonly struct TooltipEffectPill
{
    public string Label { get; }
    public string Value { get; }
    public string LinkId { get; }
    public EffectPillKind Kind { get; }

    public TooltipEffectPill(string label, string value, string linkId, EffectPillKind kind)
    {
        Label = label;
        Value = value;
        LinkId = linkId;
        Kind = kind;
    }
}

public sealed class TooltipSection
{
    public readonly List<TooltipTag> Tags = new();
    public string Body;
}

public sealed class TooltipContent
{
    public string Title;
    public TooltipTagKind? TitleIcon;
    public int? Cost;
    public bool HideDivider;
    public readonly List<TooltipTag> Tags = new();
    public readonly List<TooltipEffectPill> EffectPills = new();
    public readonly List<TooltipSection> Sections = new();
    public readonly List<GlyphShape> Shapes = new();
    public string Body;
    public string CardBody;
    public readonly Dictionary<string, TooltipContent> Links = new();
}

public static class TooltipText
{
    private static string BuffedColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipBuffed : new Color(128f / 255f, 232f / 255f, 128f / 255f, 1f));
    private static string NerfedColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipNerfed : new Color(1f, 128f / 255f, 112f / 255f, 1f));
    private static string LinkColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipLink : new Color(176f / 255f, 216f / 255f, 1f, 1f));
    private static string KindColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipKind : new Color(160f / 255f, 160f / 255f, 168f / 255f, 1f));

    private static string TriggerColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipTrigger : new Color(176f / 255f, 216f / 255f, 1f, 1f));
    private const string OnMoveDescription = "Triggers after this unit finishes a voluntary move. Disabled when ending a move on Water.";
    private static readonly Regex StepPrefixRegex = new(@"^\s*\d+\.\s*", RegexOptions.Compiled);
    private static readonly Regex DealDamageRegex = new(@"\bDeal\s+((?:<[^>]+>)*\d+(?:–\d+)?(?:</[^>]+>)*)\s+damage\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex PushRegex = new(@"\bPush\s+(?:units\s+)?((?:<[^>]+>)*\d+(?:</[^>]+>)*)\s+squares?(?:\s+away)?", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex RedundantAreaRegex = new(
        @"\s+(?:to\s+all\s+units\s+in\s+(?:area|cone|line|range)|to\s+all\s+surrounding\s+units|to\s+units\s+in\s+area|to\s+all\s+units\s+hit|to\s+first\s+unit\s+hit|to\s+orthogonally\s+adjacent\s+(?:enemies|units)|to\s+the\s+square\s+ahead|to\s+unit\s+ahead|to\s+a\s+square|to\s+a\s+unit|in\s+area\s+around\s+target|on\s+the\s+square\s+ahead|in\s+range)(?=[\.,;\s]|$)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex MultiSpaceRegex = new(@"\s{2,}", RegexOptions.Compiled);
    private static readonly Regex PlainTermRegex = new(
        @"<link=[^>]+>.*?</link>|<[^>]+>|\b(damage|dmg|health|hp|speed|spd|range|rng|push|pull|summon|draw|mana|delay|kill)\b",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static TooltipContent ForAbility(Ability ability, GridState state, Entity caster, bool isSpell = false)
    {
        var config = ability.Config;
        var content = new TooltipContent
        {
            Title = Title(config)
        };

        AddTriggerTag(ability, content, isSpell);
        AddTargetingTag(ability, content);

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

        PopulateEffectPills(ability, state, caster, content);
        content.Body = BuildBody(config, state, caster, content, compact: false);
        content.CardBody = content.EffectPills.Count > 0 ? "" : BuildBody(config, state, caster, content, compact: true);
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
        var content = new TooltipContent
        {
            Title = DisplayNames.Of(entity),
            HideDivider = true
        };
        if (IdRegistry<EntityConfig>.TryGet(entity.Id, out var config))
        {
            if (config.Cost > 0) content.Cost = config.Cost;
            AddEntityTags(config, content);
        }
        return content;
    }

    public static TooltipContent ForEntityConfig(EntityConfig config)
    {
        var lines = new List<string>
        {
            $"{config.Health} HP"
        };
        if (config.Abilities is { Count: > 0 })
        {
            var names = new List<string>();
            foreach (var abilityId in config.Abilities)
            {
                if (IdRegistry<AbilityConfig>.TryGet(abilityId, out var ability))
                {
                    names.Add(DisplayNames.Of(ability));
                }
            }
            if (names.Count > 0)
            {
                lines.Add(string.Join(", ", names));
            }
        }
        lines.Add(Kind("Hold to inspect"));
        var content = new TooltipContent
        {
            Title = DisplayNames.Of(config),
            Body = string.Join("\n", lines),
            HideDivider = true
        };
        if (config.Cost > 0) content.Cost = config.Cost;
        AddEntityTags(config, content);
        return content;
    }

    private static void AddEntityTags(EntityConfig config, TooltipContent content)
    {
        if (!config.OpeningHand) return;
        content.Links["kw:openinghand"] = new TooltipContent
        {
            Title = "Opening Hand",
            Body = $"{Kind("Keyword")}\nStarts in your opening hand."
        };
        content.Tags.Add(new TooltipTag("Opening Hand", "kw:openinghand", TooltipTagKind.Keyword));
    }

    public static TooltipContent ForTerrain(TerrainType terrain, GridState state)
    {
        IdRegistry<TerrainConfig>.TryGet(terrain.ToString(), out var config);
        var title = config != null ? Title(config) : Humanize(terrain.ToString());
        var content = new TooltipContent { Title = title };
        if (config != null && config.Abilities.Count > 0)
        {
            for (var i = 0; i < config.Abilities.Count; i++)
            {
                var ability = config.Abilities[i];
                var section = new TooltipSection
                {
                    Body = FormatTerrainDescription(ability.Description, content)
                };
                var tagKind = ability.IsPassive ? TooltipTagKind.Passive : TooltipTagKind.Trigger;
                var key = $"terrain:{terrain}:{i}";
                content.Links[key] = new TooltipContent
                {
                    Title = ability.TriggerLabel,
                    Body = $"{Kind("Trigger")}\n{ability.TriggerDescription}"
                };
                section.Tags.Add(new TooltipTag(ability.TriggerLabel, key, tagKind));
                content.Sections.Add(section);
            }
            return content;
        }
        var kind = Kind("Terrain");
        var body = config != null ? Body(config, state, null, content) : "";
        content.Body = string.IsNullOrEmpty(body) ? kind : $"{kind}\n{body}";
        return content;
    }

    private static string FormatTerrainDescription(string description, TooltipContent content)
    {
        if (string.IsNullOrEmpty(description) || !description.Contains("{OnMove}")) return description;
        content.Links["tr:moved"] = new TooltipContent
        {
            Title = "On Move",
            Body = $"{Kind("Trigger")}\n{OnMoveDescription}"
        };
        return description.Replace("{OnMove}", Link("tr:moved", TriggerColor, "On Move"));
    }

    private static void AddTriggerTag(Ability ability, TooltipContent content, bool isSpell)
    {
        if (ability.Targeting != null)
        {
            RegisterTrigger("move", "Move", "Action", "Player-targeted movement ability.", TooltipTagKind.Move, content);
            AddMoveModifierTags(ability, content);
            return;
        }

        if (ability.Trigger != null)
        {
            switch (ability.Trigger.On)
            {
                case GameEvent.Played:
                    RegisterTrigger("play", "On Play", "Trigger", "Triggers when this unit is played from hand.", TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.Summoned:
                    RegisterTrigger("summon", "On Summon", "Trigger", "Triggers when this unit is summoned by an ability.", TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.Moved:
                    RegisterTrigger("moved", "On Move", "Trigger", OnMoveDescription, TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.TurnStart:
                    RegisterTrigger("turnstart", "At Turn Start", "Trigger", "Triggers at the start of your turn in priority order.", TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.TurnEnd:
                    RegisterTrigger("turnend", "At Turn End", "Trigger", "Triggers at the end of your turn in priority order.", TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.Died:
                    RegisterTrigger("death", "On Death", "Trigger", "Triggers when this unit dies.", TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.DamageTaken:
                    RegisterTrigger("damaged", "When Damaged", "Trigger", "Triggers when this unit takes damage.", TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.DamageDealt:
                    RegisterTrigger("hit", "On Hit", "Trigger", "Triggers when this unit deals damage.", TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.GameStart:
                    RegisterTrigger("gamestart", "At Game Start", "Trigger", "Triggers at the start of the match.", TooltipTagKind.Trigger, content);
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

        if (ability.Config.Auras is { Count: > 0 })
        {
            for (var i = 0; i < ability.Config.Auras.Count; i++)
            {
                if (ReferenceEquals(ability.Config.Auras[i].When, Is.SourceDamaged))
                {
                    RegisterTrigger("damaged_state", "When Damaged", "Condition", "Active while this unit is below its starting Health.", TooltipTagKind.State, content);
                    return;
                }
            }
        }

        if (isSpell) return;

        RegisterTrigger("passive", "Passive", "Trigger", "Always active while this unit is on the board.", TooltipTagKind.Passive, content);
    }

    private static void AddMoveModifierTags(Ability ability, TooltipContent content)
    {
        var flying = false;
        var teleport = false;
        if (ability.Effects != null)
        {
            for (var i = 0; i < ability.Effects.Count; i++)
            {
                if (ability.Effects[i] is MoveEffect move)
                {
                    flying = move.Flying;
                    teleport = move.Teleport;
                    break;
                }
            }
        }

        var traversals = ability.Targeting?.SelectableArea?.Traversals;
        var traversal = traversals is { Count: > 0 } ? traversals[0] : null;

        if (traversal != null && traversal.Linear)
        {
            RegisterMoveModifier("linear", "Linear", "Must move in a straight line without turning.", content);
        }
        if (teleport)
        {
            RegisterMoveModifier("teleport", "Teleport", "Jumps directly to an open tile in range.", content);
        }
        else if (flying)
        {
            RegisterMoveModifier("fly", "Fly", "Ignores units and terrain while moving.", content);
        }
        else if (traversal != null && (traversal.Passthrough & Occupant.Occupied) != 0)
        {
            RegisterMoveModifier("phase", "Phase", "Can pass through units while moving.", content);
        }
    }

    private static void RegisterMoveModifier(string key, string label, string description, TooltipContent content)
    {
        var id = $"mv:{key}";
        content.Links[id] = new TooltipContent
        {
            Title = label,
            Body = $"{Kind("Movement")}\n{description}"
        };
        content.Tags.Add(new TooltipTag(label, id, TooltipTagKind.Targeting));
    }

    private static void AddTargetingTag(Ability ability, TooltipContent content)
    {
        if (ability == null || ability.Targeting != null) return;

        var target = ability.EffectTarget;
        if (target == null && ability.Steps is { Count: > 0 })
        {
            target = ability.Steps[0].Target;
        }

        if (target is SeekTargeting seek)
        {
            RegisterTargeting("seek", "Seek", DescribeSeek(seek), content);
            return;
        }

        if (target is ShapeTargeting shape)
        {
            if (shape.MaxHits > 0)
            {
                var desc = shape.MaxHits == 1
                    ? "Travels in a line and hits the first unit in its path."
                    : $"Travels in a line and hits up to {shape.MaxHits} units in its path.";
                RegisterTargeting("projectile", "Projectile", desc, content);
                return;
            }
            if (shape.IsWave)
            {
                RegisterTargeting("wave", "Wave", "Sweeps outward step by step through the highlighted area.", content);
                return;
            }
        }

        if (ability.Effects != null)
        {
            for (var i = 0; i < ability.Effects.Count; i++)
            {
                if (ability.Effects[i] is BoulderEffect)
                {
                    RegisterTargeting("projectile", "Projectile", "Rolls forward and hits the first unit in its path.", content);
                    return;
                }
                if (ability.Effects[i] is TreeFallEffect)
                {
                    RegisterTargeting("wave", "Wave", "Sweeps outward step by step in the fall direction.", content);
                    return;
                }
            }
        }
    }

    private static string DescribeSeek(SeekTargeting seek)
    {
        var rule = seek.Rule switch
        {
            SeekTargeting.SeekRule.LowestHealth => "lowest-HP",
            SeekTargeting.SeekRule.HighestHealth => "highest-HP",
            SeekTargeting.SeekRule.Closest => "closest",
            SeekTargeting.SeekRule.Farthest => "farthest",
            _ => "matching"
        };
        var who = (seek.Filter & Occupant.Enemy) != 0 ? "enemy" : (seek.Filter & Occupant.Ally) != 0 ? "ally" : "unit";
        return $"Automatically targets the {rule} {who} in range.";
    }

    private static void RegisterTargeting(string key, string label, string description, TooltipContent content)
    {
        var id = $"tgt:{key}";
        content.Links[id] = new TooltipContent
        {
            Title = label,
            Body = $"{Kind("Targeting")}\n{description}"
        };
        content.Tags.Add(new TooltipTag(label, id, TooltipTagKind.Targeting));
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



    private static string Title(EffectConfig config) => DisplayNames.Of(config);

    public static TooltipContent ForTerm(GameTermInfo info)
    {
        return new TooltipContent
        {
            Title = info.FullLabel,
            Body = $"{Kind("Term")}\n{info.Description}"
        };
    }

    private static string Body(EffectConfig config, GridState state, Entity caster, TooltipContent content)
    {
        return BuildBody(config, state, caster, content, compact: false);
    }

    private static void PopulateEffectPills(Ability ability, GridState state, Entity caster, TooltipContent content)
    {
        if (ability == null || ability.Targeting != null) return;
        var config = ability.Config;
        if (config == null || !string.IsNullOrEmpty(config.Description)) return;

        var pills = new List<TooltipEffectPill>();
        var allSupported = true;
        if (config.Effects is { Count: > 0 })
        {
            allSupported = TryCollectEffectPills(config.Effects, state, caster, content, pills);
        }
        else if (config.Steps is { Count: > 0 })
        {
            for (var i = 0; i < config.Steps.Count; i++)
            {
                if (!TryCollectEffectPills(config.Steps[i].Effects, state, caster, content, pills))
                {
                    allSupported = false;
                    break;
                }
            }
        }
        else if (config.Auras is { Count: > 0 })
        {
            for (var i = 0; i < config.Auras.Count; i++)
            {
                var aura = config.Auras[i];
                if (aura.EffectTarget != null || string.IsNullOrEmpty(aura.Status) || aura.Amount == null || !aura.Amount.TryGetConstant(out var amount))
                {
                    allSupported = false;
                    break;
                }
                var signed = amount > 0 ? $"+{amount}" : amount.ToString();
                var label = aura.Status.ToUpperInvariant();
                string linkId = null;
                if (GameTerms.TryParse(aura.Status, out var termInfo))
                {
                    linkId = EnsureTermLink(termInfo, content);
                    label = termInfo.FullLabel.ToUpperInvariant();
                }
                else if (IdRegistry<StatusConfig>.TryGet(aura.Status, out var statusConfig))
                {
                    linkId = $"st:{statusConfig.Id}";
                    content.Links[linkId] = ForStatusConfig(statusConfig, state);
                    label = DisplayNames.Of(statusConfig).ToUpperInvariant();
                }
                pills.Add(new TooltipEffectPill(label, signed, linkId, EffectPillKind.StatBuff));
            }
        }

        if (allSupported && pills.Count > 0)
        {
            content.EffectPills.AddRange(pills);
        }
    }

    private static bool TryCollectEffectPills(List<AbilityEffect> effects, GridState state, Entity caster, TooltipContent content, List<TooltipEffectPill> pills)
    {
        if (effects == null || effects.Count == 0) return true;
        for (var i = 0; i < effects.Count; i++)
        {
            var effect = effects[i];
            if (effect is DamageEffect damage)
            {
                if (!damage.TryGetValueRange(state, out var min, out var max)) return false;
                var val = min == max ? min.ToString() : $"{min}–{max}";
                if (damage.Repeat > 1) val = $"{val}×{damage.Repeat}";
                var linkId = EnsureTermLink(GameTerms.Get(GameTerm.Damage), content);
                pills.Add(new TooltipEffectPill("DMG", val, linkId, EffectPillKind.Damage));
                continue;
            }
            if (effect is PushEffect push)
            {
                if (!push.TryGetValueRange(state, out var min, out var max)) return false;
                var val = min == max ? min.ToString() : $"{min}–{max}";
                var term = push.Pull ? GameTerm.Pull : GameTerm.Push;
                var linkId = EnsureTermLink(GameTerms.Get(term), content);
                pills.Add(new TooltipEffectPill(push.Pull ? "PULL" : "PUSH", val, linkId, push.Pull ? EffectPillKind.Pull : EffectPillKind.Push));
                continue;
            }
            if (effect is StatusEffect status)
            {
                if (!status.TryGetValueRange(state, out var min, out var max)) return false;
                var val = min == 0 && max == 0 ? null : (min == max ? min.ToString() : $"{min}–{max}");
                var label = status.Status?.ToUpperInvariant() ?? "STATUS";
                string linkId = null;
                if (IdRegistry<StatusConfig>.TryGet(status.Status, out var statusConfig))
                {
                    linkId = $"st:{statusConfig.Id}";
                    content.Links[linkId] = ForStatusConfig(statusConfig, state);
                    label = DisplayNames.Of(statusConfig).ToUpperInvariant();
                }
                pills.Add(new TooltipEffectPill(label, val, linkId, EffectPillKind.Status));
                continue;
            }
            if (effect is DrawEffect draw)
            {
                if (!draw.TryGetValueRange(state, out var min, out var max)) return false;
                var val = min == max ? min.ToString() : $"{min}–{max}";
                var linkId = EnsureTermLink(GameTerms.Get(GameTerm.Draw), content);
                pills.Add(new TooltipEffectPill("DRAW", val, linkId, EffectPillKind.Draw));
                continue;
            }
            if (effect is KillEffect)
            {
                var linkId = EnsureTermLink(GameTerms.Get(GameTerm.Kill), content);
                pills.Add(new TooltipEffectPill("KILL", null, linkId, EffectPillKind.Kill));
                continue;
            }
            if (effect is ReturnToHandEffect)
            {
                var linkId = EnsureTermLink(GameTerms.Get(GameTerm.Bounce), content);
                pills.Add(new TooltipEffectPill("BOUNCE", null, linkId, EffectPillKind.Bounce));
                continue;
            }
            if (effect is SpawnEffect spawn && !string.IsNullOrEmpty(spawn.Unit) && IdRegistry<EntityConfig>.TryGet(spawn.Unit, out var unitConfig))
            {
                var linkId = $"unit:{unitConfig.Id}";
                content.Links[linkId] = ForEntityConfig(unitConfig);
                pills.Add(new TooltipEffectPill("SUMMON", DisplayNames.Of(unitConfig), linkId, EffectPillKind.Summon));
                continue;
            }
            if (effect is SetTerrainEffect terrain)
            {
                var terrainName = Humanize(terrain.Terrain.ToString());
                var linkId = $"terrain:{terrain.Terrain}";
                content.Links[linkId] = ForTerrain(terrain.Terrain, state);
                pills.Add(new TooltipEffectPill("TILE", terrainName, linkId, EffectPillKind.Terrain));
                continue;
            }
            return false;
        }
        return true;
    }

    private static string EnsureTermLink(GameTermInfo info, TooltipContent content)
    {
        var id = $"term:{info.Key}";
        if (!content.Links.ContainsKey(id))
        {
            content.Links[id] = ForTerm(info);
        }
        return id;
    }

    private static string BuildBody(EffectConfig config, GridState state, Entity caster, TooltipContent content, bool compact)
    {
        if (config == null) return "";
        string raw;
        if (string.IsNullOrEmpty(config.Description))
        {
            raw = AutoDescribeEffects(config, state, caster, content, compact);
            if (string.IsNullOrEmpty(raw) && config is AbilityConfig abilityConfig && abilityConfig.Auras is { Count: > 0 })
            {
                raw = AutoDescribeAuras(abilityConfig.Auras);
            }
        }
        else
        {
            raw = Descriptions.Replace(config.Description, token =>
            {
                if (!Descriptions.TryGetEffect(config, token, out var effect)) return $"{{{token}}}";
                return FormatEffectValue(effect, token, state, caster, content) ?? $"{{{token}}}";
            });
            if (compact) raw = CompressLegacyCardDescription(raw);
        }
        return RenderTerms(raw, content, compact: false);
    }

    private static string AutoDescribeAuras(List<StatusAura> auras)
    {
        var clauses = new List<string>();
        for (var i = 0; i < auras.Count; i++)
        {
            var aura = auras[i];
            if (string.IsNullOrEmpty(aura.Status) || aura.Amount == null || !aura.Amount.TryGetConstant(out var amount)) continue;
            var signed = amount > 0 ? $"+{amount}" : amount.ToString();
            clauses.Add($"Gain {signed} [{aura.Status.ToLowerInvariant()}].");
        }
        return string.Join(" ", clauses);
    }

    private static string AutoDescribeEffects(EffectConfig config, GridState state, Entity caster, TooltipContent content, bool compact)
    {
        var clauses = new List<string>();
        AppendEffectClauses(config.Effects, state, caster, content, compact, clauses);
        if (config.Steps != null)
        {
            for (var i = 0; i < config.Steps.Count; i++)
            {
                AppendEffectClauses(config.Steps[i].Effects, state, caster, content, compact, clauses);
            }
        }
        if (clauses.Count == 0) return "";
        if (compact) return string.Join(". ", clauses);
        if (clauses.Count == 1) return clauses[0];
        for (var i = 0; i < clauses.Count; i++)
        {
            clauses[i] = $"{i + 1}. {clauses[i]}";
        }
        return string.Join("\n", clauses);
    }

    private static void AppendEffectClauses(List<AbilityEffect> effects, GridState state, Entity caster, TooltipContent content, bool compact, List<string> clauses)
    {
        if (effects == null) return;
        for (var i = 0; i < effects.Count; i++)
        {
            var effect = effects[i];
            var token = effect.EffectiveDescriptionToken ?? effect.GetType().Name;
            var value = FormatEffectValue(effect, token, state, caster, content);
            var clause = effect.DescribeClause(compact, value);
            if (!string.IsNullOrEmpty(clause)) clauses.Add(clause);
        }
    }

    private static string FormatEffectValue(AbilityEffect effect, string token, GridState state, Entity caster, TooltipContent content)
    {
        if (effect is SpawnEffect spawnEffect
            && !string.IsNullOrEmpty(spawnEffect.Unit)
            && IdRegistry<EntityConfig>.TryGet(spawnEffect.Unit, out var unitConfig))
        {
            var id = $"unit:{unitConfig.Id}";
            content.Links[id] = ForEntityConfig(unitConfig);
            return Link(id, LinkColor, DisplayNames.Of(unitConfig));
        }
        if (caster != null && effect is DamageEffect damage && damage.Amount.TryGetConstant(out var baseAmount))
        {
            var roll = DamageBreakdown.ForCaster(state, caster, baseAmount);
            var id = $"val:{token}";
            content.Links[id] = Breakdown(token, roll);
            var color = roll.Amount > baseAmount ? BuffedColor : roll.Amount < baseAmount ? NerfedColor : LinkColor;
            return Link(id, color, roll.Amount.ToString());
        }
        if (!effect.TryGetValueRange(state, out var min, out var max)) return null;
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
    }

    private static string RenderTerms(string text, TooltipContent content, bool compact)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var replaced = Descriptions.ReplaceTerms(text, info => FormatTermLink(info, content, compact));
        return PlainTermRegex.Replace(replaced, match =>
        {
            if (!match.Groups[1].Success) return match.Value;
            return GameTerms.TryParse(match.Groups[1].Value, out var info)
                ? FormatTermLink(info, content, compact)
                : match.Value;
        });
    }

    private static string FormatTermLink(GameTermInfo info, TooltipContent content, bool compact)
    {
        var id = $"term:{info.Key}";
        if (!content.Links.ContainsKey(id))
        {
            content.Links[id] = ForTerm(info);
        }
        var label = compact ? info.ShortLabel : info.FullLabel;
        return Link(id, info.ColorHex, label);
    }

    private static string CompressLegacyCardDescription(string rawBody)
    {
        if (string.IsNullOrEmpty(rawBody)) return "";
        var clean = rawBody.Trim();
        var rawLines = clean.Split('\n');
        var parts = new List<string>();

        for (var i = 0; i < rawLines.Length; i++)
        {
            var line = StepPrefixRegex.Replace(rawLines[i].Trim(), "").Trim();
            if (string.IsNullOrEmpty(line)) continue;
            if (IsPureShapeBoilerplate(line)) continue;

            line = DealDamageRegex.Replace(line, "$1 [damage]");
            line = PushRegex.Replace(line, "[push] $1");
            line = RedundantAreaRegex.Replace(line, "");
            line = line.Replace("Target lowest-HP enemy", "Lowest-HP enemy");
            line = line.Replace("to lowest-HP enemy", "(lowest-HP)");
            line = line.Replace("Summon a ", "[summon] ");
            line = line.Replace("Apply ", "");
            line = line.Replace("Grant ", "");
            line = line.Replace("Roll a boulder up to 2 squares ahead", "Roll boulder");
            line = line.Replace("Send a 3-wide wave forward equal to distance moved", "[range] = dist. moved");
            line = line.Replace("Range equals distance moved", "[range] = dist. moved");
            line = line.Replace("spreading through adjacent units and Water", "spreads via units & Water");
            line = line.Replace("on empty squares", "on empty tiles");
            line = MultiSpaceRegex.Replace(line, " ").Trim().TrimEnd('.');
            if (!string.IsNullOrEmpty(line)) parts.Add(line);
        }

        return string.Join(". ", parts);
    }

    private static bool IsPureShapeBoilerplate(string line)
    {
        var lower = line.ToLowerInvariant().TrimEnd('.');
        return lower == "fire a projectile ahead"
            || lower == "fire a projectile ahead across the board"
            || lower == "shoot a projectile ahead";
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
