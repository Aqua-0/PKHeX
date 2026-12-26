using System;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace PKHeX.Core.Tests.PKM;

public class Gen7ExpansionTests
{
    [Fact]
    public void PersonalTableUsesExpansionGeometry()
    {
        PersonalTable.USUMExpansion.MaxSpeciesID.Should().Be(Gen7Expansion.MaxSpeciesID);
        PersonalTable.USUMExpansion.Count.Should().Be(1330);
        PersonalTable.USUMExpansion[1025].FormCount.Should().BeGreaterThan(0);
    }

    [Fact]
    public void PersonalAbilitiesPreserveNinthBit()
    {
        var info = new PersonalInfo7(new byte[PersonalInfo7.SIZE])
        {
            Ability1 = 311,
            Ability2 = 312,
            AbilityH = 316,
        };

        info.Ability1.Should().Be(311);
        info.Ability2.Should().Be(312);
        info.AbilityH.Should().Be(316);
        info.Write()[0x53].Should().Be(7);

        info.Ability2 = 42;
        info.Ability1.Should().Be(311);
        info.Ability2.Should().Be(42);
        info.AbilityH.Should().Be(316);
        info.Write()[0x53].Should().Be(5);
    }

    [Fact]
    public void PK7AbilityRoundTripsWithAbilityNumber()
    {
        var pk = new PK7
        {
            Ability = 316,
            AbilityNumber = 4,
        };

        var stored = new byte[pk.SIZE_STORED];
        pk.WriteDecryptedDataStored(stored);
        var reopened = new PK7(stored);

        reopened.Ability.Should().Be(316);
        reopened.AbilityNumber.Should().Be(4);

        reopened.Ability = 42;
        reopened.AbilityNumber.Should().Be(4);
        reopened.Ability.Should().Be(42);
    }

    [Fact]
    public void MoveTablesAndFilteringUseExpansionData()
    {
        MoveInfo.GetPP(EntityContext.Gen7, 742).Should().Be(5);
        MoveInfo.GetPP(EntityContext.Gen7, 920).Should().Be(10);
        MoveInfo.GetType(920, EntityContext.Gen7).Should().Be(15);
        Gen7Expansion.IsMoveAllowed(742).Should().BeTrue();
        Gen7Expansion.IsMoveAllowed(743).Should().BeFalse();
        Gen7Expansion.IsMoveAllowed(757).Should().BeFalse();
        Gen7Expansion.IsMoveAllowed(919).Should().BeTrue();
        Gen7Expansion.IsMoveAllowed(920).Should().BeTrue();
    }

    [Fact]
    public void ItemsUseExpansionNamesAndPouches()
    {
        Gen7Expansion.GeneralItemIDs.Length.Should().Be(96);
        Gen7Expansion.IsItemID(521).Should().BeFalse();
        ItemStorage7USUM.General.Contains(Gen7Expansion.NatureMint).Should().BeFalse();
        ItemStorage7USUM.Key.Contains(Gen7Expansion.NatureMint).Should().BeTrue();
        Gen7Expansion.IsItemID(505).Should().BeTrue();
        Gen7Expansion.IsItemID(959).Should().BeFalse();
        Gen7Expansion.IsItemID(1023).Should().BeTrue();
        var strings = GameInfo.GetStrings("en");
        var names = strings.GetItemStrings(EntityContext.Gen7, GameVersion.US);
        names[522].Should().Be("Heavy-Duty Boots");
        names[891].Should().Be("Nature Mint");
        names[892].Should().Be("Legend Plate");
        names[505].Should().Be("Golurkite");
        names[995].Should().Be("Raichunite X");
        names[1023].Should().NotBeNullOrEmpty();
        ItemStorage7USUM.General.IndexOf((ushort)995).Should().BeGreaterThanOrEqualTo(0);
        ItemStorage7USUM.General.IndexOf(Gen7Expansion.ReinsOfUnity).Should().Be(-1);
        ItemStorage7USUM.Key.IndexOf(Gen7Expansion.ReinsOfUnity).Should().BeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public void AbilityNamesIncludeExpansionEntries()
    {
        var names = GameInfo.GetStrings("en").abilitylist;
        names.Length.Should().Be(Gen7Expansion.MaxAbilityID + 1);
        names[311].Should().Be("Piercing Drill");
        names[317].Should().Be("Special Order");
        names[319].Should().Be("Aura Guard");
        PersonalTable.USUMExpansion.GetFormEntry(448, 2).Ability1.Should().Be(319);
        PersonalTable.USUMExpansion.GetFormEntry(978, 4).Ability1.Should().Be(317);
        names[316].Should().Be("Fire Mane");
    }

    [Fact]
    public void FormNamesUseExpansionMappings()
    {
        var strings = GameInfo.GetStrings("en");
        var mice = FormConverter.GetFormList(925, strings.Types, strings.forms, EntityContext.Gen7);
        mice.Should().Equal("Maushold Family of Three", "Maushold Family of Four");
        var pikachu = FormConverter.GetFormList(25, strings.Types, strings.forms, EntityContext.Gen7);
        var zygarde = FormConverter.GetFormList(718, strings.Types, strings.forms, EntityContext.Gen7);
        var terapagos = FormConverter.GetFormList(1024, strings.Types, strings.forms, EntityContext.Gen7);

        pikachu[8].Should().Be("World Cap Pikachu");
        zygarde[5].Should().Be("Mega Complete Zygarde");
        terapagos[2].Should().Be("Stellar Terapagos");
    }

    [Fact]
    public void PK7LegalityIsSuppressed()
    {
        var result = new LegalityAnalysis(new PK7());
        result.Valid.Should().BeTrue();
        result.Parsed.Should().BeFalse();
        result.Results.Should().BeEmpty();
    }

    [Fact]
    public void ExpandedMoveListContainsOnlyRetainedMoves()
    {
        var sav = new SAV7USUM();
        var source = new GameDataSource(GameInfo.GetStrings("en"));
        var filtered = new FilteredGameDataSource(sav, source);
        var ids = filtered.Moves.Select(z => z.Value).ToArray();

        ids.Should().Contain(742);
        ids.Should().Contain(920);
        ids.Should().NotContain(743);
        ids.Should().NotContain(757);
    }

    [Fact]
    public void EditorFiltersUnusedAbilitiesAndKeyItems()
    {
        var sav = new SAV7USUM { Version = GameVersion.UM };
        var filtered = new FilteredGameDataSource(sav, new GameDataSource(GameInfo.GetStrings("en")));
        var abilities = filtered.Abilities.Select(z => z.Value).ToArray();
        abilities.Should().Contain(317).And.Contain(319).And.NotContain(318);
        var held = filtered.Items.Select(z => z.Value).ToArray();
        held.Should().NotContain(891).And.NotContain(965);
        foreach (var id in Gen7Expansion.GeneralItemIDs)
            held.Should().Contain(id);
    }

    [Fact]
    public void UntaggedBytesArePreserved()
    {
        var pk = new PK7 { Nature = Nature.Timid };
        pk.Data[0x9E] = 25;
        pk.Data[0x9F] = 0x4D;
        pk.StatAlignment.Should().Be(Nature.Timid);
        pk.StatAlignment = Nature.Timid;
        pk.Data[0x9E].Should().Be(25);
        pk.StatAlignment = Nature.Adamant;
        pk.Data[0x9E].Should().Be((byte)Nature.Adamant);
        pk.Data[0x9F].Should().Be(0x4D);
    }

    [Fact]
    public void ExpansionMovesAndEvolutionsUsePersonalIndices()
    {
        var moves = LearnSource7USUM.Instance;
        moves.GetLearnset(884, 0).TryGetLevelLearnMove(784, out var level).Should().BeTrue();
        level.Should().Be(24);
        moves.GetEggMoves(884, 0).ToArray().Should().Contain((ushort)243);
        var tree = EvolutionTree.Evolves7.Forward;
        tree.GetForward(868, 0).Length.Should().Be(7);
        var alloy = tree.GetForward(884, 0).Span[0];
        alloy.Species.Should().Be(1018);
        alloy.Argument.Should().Be(887);
        tree.GetForward(562, 1).Span[0].LevelUp.Should().Be(1);
        tree.GetForward(83, 1).Span[0].LevelUp.Should().Be(0);
        tree.GetForward(924, 0).Span[1].Method.Should().Be(EvolutionType.LevelUpInBattleECElse);
        tree.GetForward(550, 2).Length.Should().Be(2);
        tree.GetForward(57, 0).Span[0].Method.Should().Be(EvolutionType.LevelUpUseMoveSpecial);
    }

    [Theory]
    [InlineData(922, 0, 999)]
    [InlineData(946, 0, 1000)]
    [InlineData(953, 0, 725)]
    [InlineData(57, 0, 19)]
    [InlineData(234, 0, 20)]
    [InlineData(550, 2, 293)]
    [InlineData(83, 1, 3)]
    public void ProgressAndMintsSurviveSave(ushort species, byte form, uint progress)
    {
        var pk = new PK7 { Species = species, Form = form, FormArgument = progress, Nature = Nature.Adamant, CurrentLevel = 50 };
        var attack = pk.GetStats(pk.PersonalInfo)[1];
        pk.StatAlignment = Nature.Modest;
        pk.GetStats(pk.PersonalInfo)[1].Should().BeLessThan(attack);
        FormArgumentUtil.GetType(species, form, EntityContext.Gen7).Should().Be(FormArgumentType.Raw);
        var sav = new SAV7USUM { PartyData = [pk] };
        sav.SetBoxSlotAtIndex(pk, 0);
        var copy = new SAV7USUM(sav.Write());
        foreach (var stored in new[] { copy.GetPartySlotAtIndex(0), copy.GetBoxSlotAtIndex(0) })
        {
            var reopened = (PK7)stored;
            reopened.FormArgument.Should().Be(progress);
            reopened.Nature.Should().Be(Nature.Adamant);
            reopened.StatAlignment.Should().Be(Nature.Modest);
            reopened.StatAlignment = Nature.Adamant;
            reopened.HasMint.Should().BeFalse();
        }
    }
}
