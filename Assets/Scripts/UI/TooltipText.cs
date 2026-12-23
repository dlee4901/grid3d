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

public readonly struct TooltipTag
{
    public string Label { get; }
    public string LinkId { get; }
    public TooltipTagKind Kind { get; }
    public IReadOnlyList<string> Parameters { get; }

    public TooltipTag(string label, string linkId, TooltipTagKind kind, IReadOnlyList<string> parameters = null)
    {
        Label = label;
        LinkId = linkId;
        Kind = kind;
        Parameters = parameters;
    }
}

public sealed class TooltipSection
{
    public readonly List<TooltipTag> Tags = new();
    public string Body;
}

public enum CardStatBadgeKind
{
    Damage,
    Keyword
}

public readonly struct CardBadgeParam
{
    public string Text { get; }
    public string ColorHex { get; }
    public string LinkId { get; }

    public CardBadgeParam(string text, string colorHex, string linkId)
    {
        Text = text;
        ColorHex = colorHex;
        LinkId = linkId;
    }
}

public readonly struct CardStatBadge
{
    public CardStatBadgeKind Kind { get; }
    public string Label { get; }
    public string Value { get; }
    public string ColorHex { get; }
    public string LinkId { get; }
    public IReadOnlyList<CardBadgeParam> Params { get; }

    public CardStatBadge(
        CardStatBadgeKind kind,
        string label,
        string value,
        string colorHex,
        string linkId,
        IReadOnlyList<CardBadgeParam> parameters = null)
    {
        Kind = kind;
        Label = label;
        Value = value;
        ColorHex = colorHex;
        LinkId = linkId;
        Params = parameters;
    }
}

public sealed class TooltipContent
{
    public string Title;
    public TooltipTagKind? TitleIcon;
    public int? Cost;
    public bool HideDivider;
    public string EntityCardUnitId;
    public readonly List<TooltipTag> Tags = new();
    public readonly List<TooltipSection> Sections = new();
    public readonly List<GlyphShape> Shapes = new();
    public string Body;
    public string CardBody;
    public readonly List<CardStatBadge> CardBadges = new();
    public readonly Dictionary<string, TooltipContent> Links = new();
}

public static class TooltipText
{
    private static string BuffedColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipBuffed : new Color(128f / 255f, 232f / 255f, 128f / 255f, 1f));
    private static string NerfedColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipNerfed : new Color(1f, 128f / 255f, 112f / 255f, 1f));
    private static string LinkColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipLink : new Color(176f / 255f, 216f / 255f, 1f, 1f));
    private static string KindColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipKind : new Color(160f / 255f, 160f / 255f, 168f / 255f, 1f));

    private static string TriggerColor => ColorUtility.ToHtmlStringRGB(UIPalette.Active != null ? UIPalette.Active.TooltipTrigger : new Color(176f / 255f, 216f / 255f, 1f, 1f));
    private const string OnMoveDescription = "Triggers after this entity finishes a voluntary move.";
    private static readonly Regex StepPrefixRegex = new(@"^\s*\d+\.\s*", RegexOptions.Compiled);
    private static readonly Regex DealDamageAndRegex = new(@"\bDeal\s+((?:<[^>]+>)*\d+(?:–\d+)?(?:</[^>]+>)*)\s+(?:\[damage\]|damage\b)\s+and\s+", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex DealDamagePeriodRegex = new(@"\bDeal\s+((?:<[^>]+>)*\d+(?:–\d+)?(?:</[^>]+>)*)\s+(?:\[damage\]|damage\b)\.\s+", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex DealDamageRegex = new(@"\bDeal\s+((?:<[^>]+>)*\d+(?:–\d+)?(?:</[^>]+>)*)\s+(?:\[damage\]|damage\b)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex PlainTermRegex = new(
        @"<link=[^>]+>.*?</link>|<[^>]+>|\b(lead|draw|attack|atk|defense|def|speed|spd|range|rng|barrier|shield|silence|stun|root|revive|spread|kill|terraform|plain|water|chasm|damage|dmg|health|hp|push|pull|summon|mana|delay)\b",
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
                Body = $"{Kind("Timing")}\nCounts down at start of your turn, triggering when reaching 0."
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

        var panels = TargetingShape.BuildPanels(ability, isSpell);
        for (var i = 0; i < panels.Count; i++)
        {
            content.Shapes.Add(GlyphShape.FromPanel(panels[i]));
        }

        content.Body = BuildBody(config, state, caster, content, cardStyle: false);
        content.CardBody = BuildBody(config, state, caster, content, cardStyle: true);
        return content;
    }

    public static TooltipContent ForStatus(Status status, GridState state)
    {
        var content = ForStatusConfig(status.Config, state);
        var signed = status.Config.Counter == StatusCounter.Signed;
        if (signed)
        {
            var showPlus = status.Config.Id != "Speed";
            var countText = status.Count > 0 && showPlus ? $"+{status.Count}" : status.Count.ToString();
            content.Title = $"{content.Title} {countText}";
        }
        else if (status.Config.Counter != StatusCounter.None && status.Count > 0) content.Title = $"{content.Title} {status.Count}";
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
        var content = new TooltipContent
        {
            Title = DisplayNames.Of(config),
            Body = string.Join("\n", lines),
            HideDivider = true,
            EntityCardUnitId = config.Id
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
            RegisterTrigger("move", "Move", "Action", "Voluntary movement action.", TooltipTagKind.Move, content);
            AddMoveModifierTags(ability, content);
            return;
        }

        if (ability.Trigger != null)
        {
            switch (ability.Trigger.On)
            {
                case GameEvent.Played:
                    RegisterTrigger("play", "On Play", "Trigger", "Triggers when this entity is played from hand.", TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.Summoned:
                    RegisterTrigger("summon", "On Summon", "Trigger", "Triggers when this entity is summoned by an ability.", TooltipTagKind.Trigger, content);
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
                    RegisterTrigger("death", "On Death", "Trigger", "Triggers when this entity dies.", TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.DamageTaken:
                    RegisterTrigger("damaged", "When Damaged", "Trigger", "Triggers when this entity takes damage.", TooltipTagKind.Trigger, content);
                    return;
                case GameEvent.DamageDealt:
                    RegisterTrigger("hit", "On Hit", "Trigger", "Triggers when this entity deals damage.", TooltipTagKind.Trigger, content);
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
                    RegisterTrigger("kill", "On Kill", "Trigger", "Triggers when this entity kills another entity.", TooltipTagKind.Trigger, content);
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
                    RegisterTrigger("damaged_state", "If Damaged", "Condition", "Active while this entity is below its starting Health.", TooltipTagKind.State, content);
                    return;
                }
            }
        }

        if (isSpell)
        {
            RegisterTrigger("play", "On Play", "Trigger", "Triggers when this spell is played from hand.", TooltipTagKind.Trigger, content);
            return;
        }

        RegisterTrigger("passive", "Passive", "Trigger", "Always active while this entity is on the board.", TooltipTagKind.Passive, content);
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
            RegisterMoveModifier("straight", "Straight", "Cannot turn while moving.", content);
        }
        if (teleport)
        {
            RegisterMoveModifier("teleport", "Teleport", "Can move through entities. Ignore terrain while moving.", content);
        }
        else if (flying)
        {
            RegisterMoveModifier("fly", "Fly", "Can move through entities. Ignore terrain while moving.", content);
        }
        else if (traversal != null && (traversal.Passthrough & Occupant.Occupied) != 0)
        {
            RegisterMoveModifier("pass", "Pass", "Can move through entities.", content);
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
            RegisterTargeting("seek", "Seek", DescribeSeek(seek), content, SeekParameters(seek));
            return;
        }

        if (target is ShapeTargeting shape)
        {
            if (shape.MaxHits > 0)
            {
                var desc = shape.MaxHits == 1
                    ? "Travels in a line and hits the first entity in its path."
                    : $"Travels in a line and hits up to {shape.MaxHits} entities in its path.";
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
                    RegisterTargeting("projectile", "Projectile", "Rolls forward and hits the first entity in its path.", content);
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

    private static string[] SeekParameters(SeekTargeting seek)
    {
        var parameters = new List<string>(2);
        var rule = seek.Rule switch
        {
            SeekTargeting.SeekRule.LowestHealth => "Lowest",
            SeekTargeting.SeekRule.HighestHealth => "Highest",
            SeekTargeting.SeekRule.Closest => "Closest",
            SeekTargeting.SeekRule.Farthest => "Farthest",
            _ => null
        };
        if (!string.IsNullOrEmpty(rule)) parameters.Add(rule);

        var hasEnemy = (seek.Filter & Occupant.Enemy) != 0;
        var hasAlly = (seek.Filter & Occupant.Ally) != 0;
        if (hasEnemy && !hasAlly) parameters.Add("Enemy");
        else if (hasAlly && !hasEnemy) parameters.Add("Ally");

        return parameters.Count > 0 ? parameters.ToArray() : null;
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
        var hasEnemy = (seek.Filter & Occupant.Enemy) != 0;
        var hasAlly = (seek.Filter & Occupant.Ally) != 0;
        var who = hasEnemy && !hasAlly ? "enemy" : hasAlly && !hasEnemy ? "ally" : "entity";
        return $"Automatically targets the {rule} {who} in range.";
    }

    private static void RegisterTargeting(string key, string label, string description, TooltipContent content, IReadOnlyList<string> parameters = null)
    {
        var id = $"tgt:{key}";
        content.Links[id] = new TooltipContent
        {
            Title = label,
            Body = $"{Kind("Targeting")}\n{description}"
        };
        content.Tags.Add(new TooltipTag(label, id, TooltipTagKind.Targeting, parameters));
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
        return BuildBody(config, state, caster, content, cardStyle: false);
    }

    private static string BuildBody(EffectConfig config, GridState state, Entity caster, TooltipContent content, bool cardStyle)
    {
        if (config == null) return "";
        string raw;
        if (string.IsNullOrEmpty(config.Description))
        {
            raw = AutoDescribeEffects(config, state, caster, content, cardStyle);
            if (string.IsNullOrEmpty(raw) && config is AbilityConfig abilityConfig && abilityConfig.Auras is { Count: > 0 })
            {
                raw = AutoDescribeAuras(abilityConfig.Auras, state, content, cardStyle);
            }
        }
        else
        {
            raw = Descriptions.Replace(config.Description, token =>
            {
                if (!Descriptions.TryGetEffect(config, token, out var effect)) return $"{{{token}}}";
                return FormatEffectValue(effect, token, state, caster, content) ?? $"{{{token}}}";
            });
            if (cardStyle)
            {
                RegisterCardBadges(config, state, caster, content);
                if (DealDamageRegex.IsMatch(raw))
                {
                    raw = FormatCardSentences(raw, content);
                }
            }
        }
        return RenderTerms(raw, content, cardStyle);
    }

    private static void RegisterCardBadges(EffectConfig config, GridState state, Entity caster, TooltipContent content)
    {
        RegisterEffectBadges(config.Effects, state, caster, content);
        if (config.Steps != null)
        {
            for (var i = 0; i < config.Steps.Count; i++)
            {
                RegisterEffectBadges(config.Steps[i].Effects, state, caster, content);
            }
        }
    }

    private static void RegisterEffectBadges(List<AbilityEffect> effects, GridState state, Entity caster, TooltipContent content)
    {
        if (effects == null) return;
        for (var i = 0; i < effects.Count; i++)
        {
            var effect = effects[i];
            var token = effect.EffectiveDescriptionToken ?? effect.GetType().Name;
            var value = FormatEffectValue(effect, token, state, caster, content);
            TryRegisterEffectBadge(effect, value, content);
        }
    }

    private static bool TryRegisterEffectBadge(AbilityEffect effect, string value, TooltipContent content)
    {
        if (effect is DamageEffect damage && !string.IsNullOrEmpty(value) && !HasCardBadge(content, CardStatBadgeKind.Damage))
        {
            var label = damage.Repeat > 1 ? $"{value}×{damage.Repeat}" : value;
            RegisterDamageBadge(content, label);
            return true;
        }
        if (effect is SpreadDamageEffect && !string.IsNullOrEmpty(value) && !HasCardBadge(content, CardStatBadgeKind.Damage))
        {
            RegisterDamageBadge(content, value);
            return true;
        }
        if (effect is PushEffect push && !string.IsNullOrEmpty(value))
        {
            RegisterTermBadge(content, push.Pull ? GameTerm.Pull : GameTerm.Push, value);
            return true;
        }
        if (effect is DrawEffect && !string.IsNullOrEmpty(value))
        {
            RegisterTermBadge(content, GameTerm.Draw, value);
            return true;
        }
        if (effect is SpawnEffect spawnEffect
            && !string.IsNullOrEmpty(spawnEffect.Unit)
            && IdRegistry<EntityConfig>.TryGet(spawnEffect.Unit, out var unitConfig))
        {
            RegisterSummonBadge(content, unitConfig);
            return true;
        }
        if (effect is SetTerrainEffect setTerrain
            && TryGetTerrainTerm(setTerrain.Terrain, out var terrainTerm))
        {
            RegisterTerraformBadge(content, terrainTerm);
            return true;
        }
        if (effect is LeadEffect)
        {
            RegisterTermBadge(content, GameTerm.Lead);
            return true;
        }
        if (effect is BoulderEffect boulder)
        {
            if (!string.IsNullOrEmpty(value) && !HasCardBadge(content, CardStatBadgeKind.Damage))
            {
                RegisterDamageBadge(content, value);
            }
            if (boulder.Push.TryGetRange(out var pMin, out var pMax) && pMax > 0)
            {
                var pushVal = pMin == pMax ? pMin.ToString() : $"{pMin}–{pMax}";
                RegisterTermBadge(content, GameTerm.Push, pushVal);
            }
            if (!string.IsNullOrEmpty(boulder.SpawnUnit) && IdRegistry<EntityConfig>.TryGet(boulder.SpawnUnit, out var boulderUnit))
            {
                RegisterSummonBadge(content, boulderUnit);
            }
            return true;
        }
        return false;
    }

    private static string FormatCardSentences(string rawBody, TooltipContent content)
    {
        if (string.IsNullOrEmpty(rawBody)) return "";
        var lines = rawBody.Trim().Split('\n');
        var sentences = new List<string>(lines.Length);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = StepPrefixRegex.Replace(lines[i].Trim(), "").Trim();
            if (string.IsNullOrEmpty(line)) continue;
            if (!HasCardBadge(content, CardStatBadgeKind.Damage))
            {
                var andMatch = DealDamageAndRegex.Match(line);
                if (andMatch.Success && andMatch.Index == 0)
                {
                    RegisterDamageBadge(content, andMatch.Groups[1].Value);
                    line = CapitalizeFirstLetter(line.Substring(andMatch.Length).Trim());
                    if (!string.IsNullOrEmpty(line)) sentences.Add(line);
                    continue;
                }
                var periodMatch = DealDamagePeriodRegex.Match(line);
                if (periodMatch.Success && periodMatch.Index == 0)
                {
                    RegisterDamageBadge(content, periodMatch.Groups[1].Value);
                    line = CapitalizeFirstLetter(line.Substring(periodMatch.Length).Trim());
                    if (!string.IsNullOrEmpty(line)) sentences.Add(line);
                    continue;
                }
                var plainMatch = DealDamageRegex.Match(line);
                if (plainMatch.Success && plainMatch.Index == 0)
                {
                    RegisterDamageBadge(content, plainMatch.Groups[1].Value);
                    line = line.Substring(plainMatch.Length).TrimStart(' ', '.');
                    if (!string.IsNullOrEmpty(line)) sentences.Add(line);
                    continue;
                }
            }
            line = DealDamageRegex.Replace(line, "[damage] $1");
            sentences.Add(line);
        }
        return string.Join(" ", sentences);
    }

    private static bool HasCardBadge(TooltipContent content, CardStatBadgeKind kind)
    {
        for (var i = 0; i < content.CardBadges.Count; i++)
        {
            if (content.CardBadges[i].Kind == kind) return true;
        }
        return false;
    }

    private static void RegisterDamageBadge(TooltipContent content, string value)
    {
        content.CardBadges.Add(new CardStatBadge(CardStatBadgeKind.Damage, null, value, null, "term:damage"));
        if (!content.Links.ContainsKey("term:damage"))
        {
            content.Links["term:damage"] = ForTerm(GameTerms.Get(GameTerm.Damage));
        }
    }

    private static void RegisterTermBadge(TooltipContent content, GameTerm term, string value = null)
    {
        var info = GameTerms.Get(term);
        var linkId = $"term:{info.Key}";
        content.CardBadges.Add(new CardStatBadge(CardStatBadgeKind.Keyword, info.FullLabel.ToUpperInvariant(), value, info.ColorHex, linkId));
        if (!content.Links.ContainsKey(linkId))
        {
            content.Links[linkId] = ForTerm(info);
        }
    }

    private static void RegisterSummonBadge(TooltipContent content, EntityConfig unitConfig)
    {
        var summonInfo = GameTerms.Get(GameTerm.Summon);
        var summonLinkId = $"term:{summonInfo.Key}";
        if (!content.Links.ContainsKey(summonLinkId))
        {
            content.Links[summonLinkId] = ForTerm(summonInfo);
        }
        var unitLinkId = $"unit:{unitConfig.Id}";
        if (!content.Links.ContainsKey(unitLinkId))
        {
            content.Links[unitLinkId] = ForEntityConfig(unitConfig);
        }
        var parameters = new List<CardBadgeParam>
        {
            new CardBadgeParam(DisplayNames.Of(unitConfig).ToUpperInvariant(), "FFFFFF", unitLinkId)
        };
        content.CardBadges.Add(new CardStatBadge(
            CardStatBadgeKind.Keyword,
            "SUMMON",
            null,
            summonInfo.ColorHex,
            summonLinkId,
            parameters));
    }

    private static void RegisterTerraformBadge(TooltipContent content, GameTerm terrainTerm)
    {
        var terraformInfo = GameTerms.Get(GameTerm.Terraform);
        var terraformLinkId = $"term:{terraformInfo.Key}";
        if (!content.Links.ContainsKey(terraformLinkId))
        {
            content.Links[terraformLinkId] = ForTerm(terraformInfo);
        }
        var terrainInfo = GameTerms.Get(terrainTerm);
        var terrainLinkId = $"term:{terrainInfo.Key}";
        if (!content.Links.ContainsKey(terrainLinkId))
        {
            content.Links[terrainLinkId] = ForTerm(terrainInfo);
        }
        var parameters = new List<CardBadgeParam>
        {
            new CardBadgeParam(terrainInfo.FullLabel.ToUpperInvariant(), terrainInfo.ColorHex, terrainLinkId)
        };
        content.CardBadges.Add(new CardStatBadge(
            CardStatBadgeKind.Keyword,
            "TERRAFORM",
            null,
            terraformInfo.ColorHex,
            terraformLinkId,
            parameters));
    }

    private static bool TryGetTerrainTerm(TerrainType terrain, out GameTerm term)
    {
        switch (terrain)
        {
            case TerrainType.Plain:
                term = GameTerm.Plain;
                return true;
            case TerrainType.Water:
                term = GameTerm.Water;
                return true;
            case TerrainType.Chasm:
                term = GameTerm.Chasm;
                return true;
            default:
                term = default;
                return false;
        }
    }

    private static string CapitalizeFirstLetter(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        if (text[0] == '[') return text;
        if (char.IsLower(text[0])) return char.ToUpperInvariant(text[0]) + text.Substring(1);
        return text;
    }

    private static string AutoDescribeAuras(List<StatusAura> auras, GridState state, TooltipContent content, bool cardStyle)
    {
        var clauses = new List<string>();
        for (var i = 0; i < auras.Count; i++)
        {
            var aura = auras[i];
            if (string.IsNullOrEmpty(aura.Status) || aura.Amount == null || !aura.Amount.TryGetConstant(out var amount)) continue;
            var signed = amount > 0 && aura.Status != "Speed" ? $"+{amount}" : amount.ToString();
            var statusKey = aura.Status.ToLowerInvariant();
            clauses.Add($"Gain {signed} [{statusKey}].");
        }
        return string.Join(" ", clauses);
    }

    private static string AutoDescribeEffects(EffectConfig config, GridState state, Entity caster, TooltipContent content, bool cardStyle)
    {
        var clauses = new List<string>();
        AppendEffectClauses(config.Effects, state, caster, content, cardStyle, clauses);
        if (config.Steps != null)
        {
            for (var i = 0; i < config.Steps.Count; i++)
            {
                AppendEffectClauses(config.Steps[i].Effects, state, caster, content, cardStyle, clauses);
            }
        }
        if (clauses.Count == 0) return "";
        if (cardStyle) return string.Join(" ", clauses);
        if (clauses.Count == 1) return clauses[0];
        for (var i = 0; i < clauses.Count; i++)
        {
            clauses[i] = $"{i + 1}. {clauses[i]}";
        }
        return string.Join("\n", clauses);
    }

    private static void AppendEffectClauses(List<AbilityEffect> effects, GridState state, Entity caster, TooltipContent content, bool cardStyle, List<string> clauses)
    {
        if (effects == null) return;
        for (var i = 0; i < effects.Count; i++)
        {
            var effect = effects[i];
            var token = effect.EffectiveDescriptionToken ?? effect.GetType().Name;
            var value = FormatEffectValue(effect, token, state, caster, content);
            if (cardStyle && TryRegisterEffectBadge(effect, value, content))
            {
                if (effect is SetTerrainEffect setTerrain && setTerrain.RequireEmpty)
                {
                    clauses.Add("Can only target empty squares.");
                }
                continue;
            }
            var clause = effect.DescribeClause(cardStyle, value);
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
            var text = statusConfig.Counter == StatusCounter.None || (min == 0 && max == 0) ? label : $"{value} {label}";
            return Link(id, LinkColor, text);
        }
        return value;
    }

    private static string RenderTerms(string text, TooltipContent content, bool cardStyle)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var replaced = Descriptions.ReplaceTerms(text, info => FormatTermLink(info, content, cardStyle, null, allowCardSymbol: true));
        return PlainTermRegex.Replace(replaced, match =>
        {
            if (!match.Groups[1].Success) return match.Value;
            var matchedText = match.Groups[1].Value;
            return GameTerms.TryParse(matchedText, out var info)
                ? FormatTermLink(info, content, cardStyle, matchedText, allowCardSymbol: false)
                : match.Value;
        });
    }

    private static string FormatTermLink(
        GameTermInfo info,
        TooltipContent content,
        bool cardStyle,
        string displayText = null,
        bool allowCardSymbol = true)
    {
        var id = $"term:{info.Key}";
        if (!content.Links.ContainsKey(id))
        {
            content.Links[id] = ForTerm(info);
        }
        if (allowCardSymbol && cardStyle && TermIconSprites.IsCardSymbol(info.Key))
        {
            return Link(id, info.ColorHex, $"<sprite name=\"{info.Key}\" color=#{info.ColorHex}>");
        }
        if (!string.IsNullOrEmpty(displayText))
        {
            return Link(id, info.ColorHex, displayText);
        }
        var text = TermIconSprites.HasIcon(info.Key)
            ? $"<sprite name=\"{info.Key}\" color=#{info.ColorHex}> {info.FullLabel}"
            : info.FullLabel;
        return Link(id, info.ColorHex, text);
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
