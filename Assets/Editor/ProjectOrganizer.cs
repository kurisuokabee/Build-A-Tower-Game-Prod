#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-click Unity Editor tool that safely reorganizes your entire project
/// (Scripts, ScriptableObjects, Prefabs, Sprites, Audio, Materials, Fonts, Settings)
/// using AssetDatabase.MoveAsset so every .meta GUID and Prefab/Scene reference stays intact.
///
/// Place this file at: Assets/Editor/ProjectOrganizer.cs
/// </summary>
public static class ProjectOrganizer
{
    private const string DefaultScriptsRoot = "Assets/Scripts";

    // Scripts to reorganize (script filename without .cs -> target subfolder relative to Assets/Scripts).
    private static readonly Dictionary<string, string> ScriptMoves = new()
    {
        // 1. Shared Attackables -> Attackables/Core
        { "AttackableHealth", "Attackables/Core" },
        { "AttackableReward", "Attackables/Core" },
        { "AttackableSlow", "Attackables/Core" },
        { "AttackableWet", "Attackables/Core" },
        { "AttackablePinned", "Attackables/Core" },
        { "AttackableTargetFinder", "Attackables/Core" },
        { "AttackableTargetRegistry", "Attackables/Core" },

        // 2. Tower Sections grouped by type -> Tower/TowerSections/Types/<Type>
        { "ArrowTowerBehaviour", "Tower/TowerSections/Types/Arrow" },
        { "ArrowFiringController", "Tower/TowerSections/Types/Arrow" },
        { "ArrowProjectile", "Tower/TowerSections/Types/Arrow" },

        { "CannonTowerBehaviour", "Tower/TowerSections/Types/Cannon" },
        { "CannonFiringController", "Tower/TowerSections/Types/Cannon" },
        { "CannonProjectile", "Tower/TowerSections/Types/Cannon" },

        { "FlailTowerBehaviour", "Tower/TowerSections/Types/Flail" },
        { "FlailWeaponController", "Tower/TowerSections/Types/Flail" },
        { "FlailWeaponHitbox", "Tower/TowerSections/Types/Flail" },

        { "KnightsTowerBehaviour", "Tower/TowerSections/Types/Knights" },
        { "KnightFamiliarController", "Tower/TowerSections/Types/Knights" },
        { "KnightWeaponHitbox", "Tower/TowerSections/Types/Knights" },

        { "SpearTowerBehaviour", "Tower/TowerSections/Types/Spear" },
        { "SpearAttackController", "Tower/TowerSections/Types/Spear" },

        { "TridentTowerBehaviour", "Tower/TowerSections/Types/Trident" },
        { "TridentAttackController", "Tower/TowerSections/Types/Trident" },
        { "TridentProjectile", "Tower/TowerSections/Types/Trident" },
        { "TridentWaterBall", "Tower/TowerSections/Types/Trident" },

        { "WhirlwindTowerBehaviour", "Tower/TowerSections/Types/Whirlwind" },
        { "WhirlwindFiringController", "Tower/TowerSections/Types/Whirlwind" },
        { "WhirlwindEffect", "Tower/TowerSections/Types/Whirlwind" },
        { "WhirlwindProjectileRegistry", "Tower/TowerSections/Types/Whirlwind" },
        { "IWhirlwindAffectable", "Tower/TowerSections/Types/Whirlwind" },
        { "WindProjectile", "Tower/TowerSections/Types/Whirlwind" },
        { "WindSliceProjectile", "Tower/TowerSections/Types/Whirlwind" },

        // 3. Abyss Bosses -> Core + Abyss1/2/3
        { "BossController", "Abyss/Bosses/Core" },
        { "BossData", "Abyss/Bosses/Core" },
        { "BossProjectile", "Abyss/Bosses/Core" },
        { "BossShield", "Abyss/Bosses/Core" },

        { "Abyss1Boss", "Abyss/Bosses/Abyss1" },
        { "Abyss1Movement", "Abyss/Bosses/Abyss1" },
        { "Abyss1AttackController", "Abyss/Bosses/Abyss1" },

        { "Abyss2Boss", "Abyss/Bosses/Abyss2" },
        { "Abyss2Movement", "Abyss/Bosses/Abyss2" },
        { "Abyss2AttackController", "Abyss/Bosses/Abyss2" },
        { "Abyss2Clone", "Abyss/Bosses/Abyss2" },

        { "Abyss3Boss", "Abyss/Bosses/Abyss3" },
        { "Abyss3Movement", "Abyss/Bosses/Abyss3" },
        { "Abyss3AttackController", "Abyss/Bosses/Abyss3" },
        { "Abyss3Minion", "Abyss/Bosses/Abyss3" },

        // 4. Sakero Emotions & Core + Tower/Shared cleanup
        { "SakeroEmotionData", "Tower/Sakero/Emotions" },
        { "SakeroEmotionLoadout", "Tower/Sakero/Emotions" },
        { "SakeroEmotionSelectionManager", "Tower/Sakero/Emotions" },

        { "SakeroSelectionManager", "Tower/Sakero/Core" },
        { "SakeroSpawner", "Tower/Sakero/Core" },
        { "SakeroFallingAnimation", "Tower/Sakero/Core" },
        { "ParticleFollowSakero", "Tower/Sakero/Core" },

        { "TowerUtilities", "Tower/TowerSections/Core" },

        // 5. Shared VFX -> Effects
        { "ExplosionEffect", "Effects" },
        { "ExplosionRing", "Effects" },
        { "PixelRing", "Effects" },
        { "ParticleEffectPlayer", "Effects" },
        { "TowerImpactEffect", "Effects" },

        // 6. Misplaced UI / Core scripts
        { "TextPopup", "UI/Popups" },
        { "CustomCursor", "UI/Common" },
        { "CameraShake", "Core" },
        { "TowerSectionUnlockOverlay", "Tower/TowerSections/UI" }
    };

    // Exact non-script asset moves (current path -> organized path).
    private static readonly (string Source, string Target)[] AssetMoves =
    {
        // --- Root Settings, Fonts, Loose Files ---
        ("Assets/DefaultVolumeProfile.asset", "Assets/Settings/DefaultVolumeProfile.asset"),
        ("Assets/InputSystem_Actions.inputactions", "Assets/Settings/InputSystem_Actions.inputactions"),
        ("Assets/UniversalRenderPipelineGlobalSettings.asset", "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset"),
        ("Assets/Menu And Audio.prefab", "Assets/Prefabs/Audio/Menu And Audio.prefab"),
        ("Assets/Passage 7 SDF.asset", "Assets/Art/Fonts/Passage 7 SDF.asset"),
        ("Assets/Passage 7.ttf", "Assets/Art/Fonts/Passage 7.ttf"),
        ("Assets/Square.png", "Assets/Art/Sprites/Misc/Square.png"),
        ("Assets/texture_08.png", "Assets/Art/Sprites/Misc/texture_08.png"),

        // --- ScriptableObjects (Datas -> ScriptableObjects) ---
        ("Assets/Datas/Bliss.asset", "Assets/ScriptableObjects/Emotions/Bliss.asset"),
        ("Assets/Datas/Boredom.asset", "Assets/ScriptableObjects/Emotions/Boredom.asset"),
        ("Assets/Datas/Rage.asset", "Assets/ScriptableObjects/Emotions/Rage.asset"),
        ("Assets/Datas/Resolve.asset", "Assets/ScriptableObjects/Emotions/Resolve.asset"),
        ("Assets/Datas/Serenity.asset", "Assets/ScriptableObjects/Emotions/Serenity.asset"),
        ("Assets/Datas/Zeal.asset", "Assets/ScriptableObjects/Emotions/Zeal.asset"),

        ("Assets/Datas/Debris/Blocks Debris.asset", "Assets/ScriptableObjects/Debris/Blocks Debris.asset"),
        ("Assets/Datas/Debris/EXP Debris.asset", "Assets/ScriptableObjects/Debris/EXP Debris.asset"),
        ("Assets/Datas/Debris/Upgrade Debris.asset", "Assets/ScriptableObjects/Debris/Upgrade Debris.asset"),

        ("Assets/Datas/Enemy/Boss Level 1.asset", "Assets/ScriptableObjects/Bosses/Boss Level 1.asset"),
        ("Assets/Datas/Enemy/Boss Level 2.asset", "Assets/ScriptableObjects/Bosses/Boss Level 2.asset"),
        ("Assets/Datas/Enemy/Boss Level 3.asset", "Assets/ScriptableObjects/Bosses/Boss Level 3.asset"),
        ("Assets/Datas/Enemy/Enemy 1.asset", "Assets/ScriptableObjects/Enemies/Enemy 1.asset"),
        ("Assets/Datas/Enemy/Enemy 2.asset", "Assets/ScriptableObjects/Enemies/Enemy 2.asset"),

        ("Assets/Datas/Tower Section/ArrowSection.asset", "Assets/ScriptableObjects/TowerSections/ArrowSection.asset"),
        ("Assets/Datas/Tower Section/CannonSection.asset", "Assets/ScriptableObjects/TowerSections/CannonSection.asset"),
        ("Assets/Datas/Tower Section/CopySection.asset", "Assets/ScriptableObjects/TowerSections/CopySection.asset"),
        ("Assets/Datas/Tower Section/FlailSection.asset", "Assets/ScriptableObjects/TowerSections/FlailSection.asset"),
        ("Assets/Datas/Tower Section/KnightsSection.asset", "Assets/ScriptableObjects/TowerSections/KnightsSection.asset"),
        ("Assets/Datas/Tower Section/SpearSection.asset", "Assets/ScriptableObjects/TowerSections/SpearSection.asset"),
        ("Assets/Datas/Tower Section/TridentSection.asset", "Assets/ScriptableObjects/TowerSections/TridentSection.asset"),
        ("Assets/Datas/Tower Section/WhirlwindSection.asset", "Assets/ScriptableObjects/TowerSections/WhirlwindSection.asset"),

        ("Assets/Datas/Wands/BlackholeWandData.asset", "Assets/ScriptableObjects/Wands/BlackholeWandData.asset"),
        ("Assets/Datas/Wands/BlizzardWandData.asset", "Assets/ScriptableObjects/Wands/BlizzardWandData.asset"),
        ("Assets/Datas/Wands/ElectricWandData.asset", "Assets/ScriptableObjects/Wands/ElectricWandData.asset"),
        ("Assets/Datas/Wands/IceWandData.asset", "Assets/ScriptableObjects/Wands/IceWandData.asset"),
        ("Assets/Datas/Wands/MeteorWandData.asset", "Assets/ScriptableObjects/Wands/MeteorWandData.asset"),
        ("Assets/Datas/Wands/StoneWandData.asset", "Assets/ScriptableObjects/Wands/StoneWandData.asset"),
        ("Assets/Datas/Wands/ThunderCloudWandData.asset", "Assets/ScriptableObjects/Wands/ThunderCloudWandData.asset"),
        ("Assets/Datas/Wands/VortexWandData.asset", "Assets/ScriptableObjects/Wands/VortexWandData.asset"),

        // --- Prefabs ---
        ("Assets/Prefabs/Global Volume.prefab", "Assets/Prefabs/Core/Global Volume.prefab"),
        ("Assets/Prefabs/Object Pooling Manager.prefab", "Assets/Prefabs/Core/Object Pooling Manager.prefab"),
        ("Assets/Prefabs/Enemy.prefab", "Assets/Prefabs/Attackables/Enemies/Enemy.prefab"),
        ("Assets/Prefabs/Enemy Projectile.prefab", "Assets/Prefabs/Attackables/Enemies/Enemy Projectile.prefab"),
        ("Assets/Prefabs/EXP Debris.prefab", "Assets/Prefabs/Attackables/Debris/EXP Debris.prefab"),
        ("Assets/Prefabs/Mana Debris.prefab", "Assets/Prefabs/Attackables/Debris/Mana Debris.prefab"),
        ("Assets/Prefabs/Upgrade Debris.prefab", "Assets/Prefabs/Attackables/Debris/Upgrade Debris.prefab"),

        ("Assets/Prefabs/Abyss Bosses/Abyss 1.prefab", "Assets/Prefabs/Abyss/Bosses/Abyss 1.prefab"),
        ("Assets/Prefabs/Abyss Bosses/Abyss 1 Projectile.prefab", "Assets/Prefabs/Abyss/Bosses/Abyss 1 Projectile.prefab"),
        ("Assets/Prefabs/Abyss Bosses/Abyss 2.prefab", "Assets/Prefabs/Abyss/Bosses/Abyss 2.prefab"),
        ("Assets/Prefabs/Abyss Bosses/Abyss 3.prefab", "Assets/Prefabs/Abyss/Bosses/Abyss 3.prefab"),

        ("Assets/Prefabs/Audio Prefabs/AUDIO MANAGER.prefab", "Assets/Prefabs/Audio/AUDIO MANAGER.prefab"),
        ("Assets/Prefabs/Audio Prefabs/Music Manager.prefab", "Assets/Prefabs/Audio/Music Manager.prefab"),
        ("Assets/Prefabs/Audio Prefabs/SoundFX MANAGER.prefab", "Assets/Prefabs/Audio/SoundFX MANAGER.prefab"),
        ("Assets/Prefabs/Audio Prefabs/SoundFXObject.prefab", "Assets/Prefabs/Audio/SoundFXObject.prefab"),
        ("Assets/Prefabs/Audio Prefabs/Volume Sliders Panel.prefab", "Assets/Prefabs/Audio/Volume Sliders Panel.prefab"),

        ("Assets/Prefabs/Sakero/Pixel Line.mat", "Assets/Art/Materials/Pixel Line.mat"),
        ("Assets/Prefabs/Sakero/Explosion Effect.prefab", "Assets/Prefabs/Effects/Explosion Effect.prefab"),
        ("Assets/Prefabs/Sakero/BlackholeWandBehavior.prefab", "Assets/Prefabs/Sakero/Wands/BlackholeWandBehavior.prefab"),
        ("Assets/Prefabs/Sakero/BlizzardWandBehavior.prefab", "Assets/Prefabs/Sakero/Wands/BlizzardWandBehavior.prefab"),
        ("Assets/Prefabs/Sakero/ElectricWandBehaviour .prefab", "Assets/Prefabs/Sakero/Wands/ElectricWandBehaviour .prefab"),
        ("Assets/Prefabs/Sakero/IceWandBehaviour.prefab", "Assets/Prefabs/Sakero/Wands/IceWandBehaviour.prefab"),
        ("Assets/Prefabs/Sakero/MeteorWandBehaviour .prefab", "Assets/Prefabs/Sakero/Wands/MeteorWandBehaviour .prefab"),
        ("Assets/Prefabs/Sakero/StoneWandBehaviour.prefab", "Assets/Prefabs/Sakero/Wands/StoneWandBehaviour.prefab"),
        ("Assets/Prefabs/Sakero/ThunderCloudWandBehavior.prefab", "Assets/Prefabs/Sakero/Wands/ThunderCloudWandBehavior.prefab"),
        ("Assets/Prefabs/Sakero/VortexWandBehaviour .prefab", "Assets/Prefabs/Sakero/Wands/VortexWandBehaviour .prefab"),
        ("Assets/Prefabs/Sakero/BlackholeEffect.prefab", "Assets/Prefabs/Sakero/ProjectilesAndEffects/BlackholeEffect.prefab"),
        ("Assets/Prefabs/Sakero/Blizzard.prefab", "Assets/Prefabs/Sakero/ProjectilesAndEffects/Blizzard.prefab"),
        ("Assets/Prefabs/Sakero/ElectricLightning.prefab", "Assets/Prefabs/Sakero/ProjectilesAndEffects/ElectricLightning.prefab"),
        ("Assets/Prefabs/Sakero/Ice Projectile.prefab", "Assets/Prefabs/Sakero/ProjectilesAndEffects/Ice Projectile.prefab"),
        ("Assets/Prefabs/Sakero/Meteor Projectile.prefab", "Assets/Prefabs/Sakero/ProjectilesAndEffects/Meteor Projectile.prefab"),
        ("Assets/Prefabs/Sakero/Stone Projectile.prefab", "Assets/Prefabs/Sakero/ProjectilesAndEffects/Stone Projectile.prefab"),
        ("Assets/Prefabs/Sakero/ThunderCloud.prefab", "Assets/Prefabs/Sakero/ProjectilesAndEffects/ThunderCloud.prefab"),
        ("Assets/Prefabs/Sakero/VortextEffect.prefab", "Assets/Prefabs/Sakero/ProjectilesAndEffects/VortextEffect.prefab"),

        ("Assets/Prefabs/Tower Sections/Reward Text.prefab", "Assets/Prefabs/UI/Reward Text.prefab"),
        ("Assets/Prefabs/Tower Sections/Tower Section.prefab", "Assets/Prefabs/TowerSections/Core/Tower Section.prefab"),
        ("Assets/Prefabs/Tower Sections/TowerSectionGhost.prefab", "Assets/Prefabs/TowerSections/Core/TowerSectionGhost.prefab"),
        ("Assets/Prefabs/Tower Sections/ArrowAttackBehavior.prefab", "Assets/Prefabs/TowerSections/Behaviours/ArrowAttackBehavior.prefab"),
        ("Assets/Prefabs/Tower Sections/CannonTowerBehavior.prefab", "Assets/Prefabs/TowerSections/Behaviours/CannonTowerBehavior.prefab"),
        ("Assets/Prefabs/Tower Sections/FlailTowerBehavior.prefab", "Assets/Prefabs/TowerSections/Behaviours/FlailTowerBehavior.prefab"),
        ("Assets/Prefabs/Tower Sections/KnightTowerBehavior.prefab", "Assets/Prefabs/TowerSections/Behaviours/KnightTowerBehavior.prefab"),
        ("Assets/Prefabs/Tower Sections/SpearTowerBehavior.prefab", "Assets/Prefabs/TowerSections/Behaviours/SpearTowerBehavior.prefab"),
        ("Assets/Prefabs/Tower Sections/TridentTowerBehavior.prefab", "Assets/Prefabs/TowerSections/Behaviours/TridentTowerBehavior.prefab"),
        ("Assets/Prefabs/Tower Sections/WhirlwindTowerBehavior.prefab", "Assets/Prefabs/TowerSections/Behaviours/WhirlwindTowerBehavior.prefab"),
        ("Assets/Prefabs/Tower Sections/Arrow Projectile.prefab", "Assets/Prefabs/TowerSections/Projectiles/Arrow Projectile.prefab"),
        ("Assets/Prefabs/Tower Sections/Cannon Projectile.prefab", "Assets/Prefabs/TowerSections/Projectiles/Cannon Projectile.prefab"),
        ("Assets/Prefabs/Tower Sections/Trident Projectile.prefab", "Assets/Prefabs/TowerSections/Projectiles/Trident Projectile.prefab"),
        ("Assets/Prefabs/Tower Sections/Water Projectile.prefab", "Assets/Prefabs/TowerSections/Projectiles/Water Projectile.prefab"),
        ("Assets/Prefabs/Tower Sections/Whirlwind Effect.prefab", "Assets/Prefabs/TowerSections/Projectiles/Whirlwind Effect.prefab"),
        ("Assets/Prefabs/Tower Sections/Wind Projectile.prefab", "Assets/Prefabs/TowerSections/Projectiles/Wind Projectile.prefab"),
        ("Assets/Prefabs/Tower Sections/Wind Slice Projectile.prefab", "Assets/Prefabs/TowerSections/Projectiles/Wind Slice Projectile.prefab"),

        // --- Audio (all clips stay inside Resources/Audio/ subfolders so AudioLibrary.cs loads them recursively) ---
        ("Assets/Resources/Audio/Audio Mixer.mixer", "Assets/Audio/Mixers/Audio Mixer.mixer"),
        ("Assets/Resources/Audio/ArrowAttack.wav", "Assets/Resources/Audio/Combat/ArrowAttack.wav"),
        ("Assets/Resources/Audio/CannonAttack.wav", "Assets/Resources/Audio/Combat/CannonAttack.wav"),
        ("Assets/Resources/Audio/Electric.wav", "Assets/Resources/Audio/Combat/Electric.wav"),
        ("Assets/Resources/Audio/Explosion.wav", "Assets/Resources/Audio/Combat/Explosion.wav"),
        ("Assets/Resources/Audio/FlailSwing.wav", "Assets/Resources/Audio/Combat/FlailSwing.wav"),
        ("Assets/Resources/Audio/Hit.wav", "Assets/Resources/Audio/Combat/Hit.wav"),
        ("Assets/Resources/Audio/IceAttack.wav", "Assets/Resources/Audio/Combat/IceAttack.wav"),
        ("Assets/Resources/Audio/MeteorAttack.wav", "Assets/Resources/Audio/Combat/MeteorAttack.wav"),
        ("Assets/Resources/Audio/SakeroHit.wav", "Assets/Resources/Audio/Combat/SakeroHit.wav"),
        ("Assets/Resources/Audio/SpearAttack.wav", "Assets/Resources/Audio/Combat/SpearAttack.wav"),
        ("Assets/Resources/Audio/Vortex.wav", "Assets/Resources/Audio/Combat/Vortex.wav"),

        ("Assets/Resources/Audio/Boss1Attack.wav", "Assets/Resources/Audio/Bosses/Boss1Attack.wav"),
        ("Assets/Resources/Audio/Boss1Move.wav", "Assets/Resources/Audio/Bosses/Boss1Move.wav"),
        ("Assets/Resources/Audio/Boss1Spawn.wav", "Assets/Resources/Audio/Bosses/Boss1Spawn.wav"),
        ("Assets/Resources/Audio/Boss2Spawn.wav", "Assets/Resources/Audio/Bosses/Boss2Spawn.wav"),
        ("Assets/Resources/Audio/Boss3Spawn.wav", "Assets/Resources/Audio/Bosses/Boss3Spawn.wav"),
        ("Assets/Resources/Audio/BossProjectile.wav", "Assets/Resources/Audio/Bosses/BossProjectile.wav"),
        ("Assets/Resources/Audio/BossShield.wav", "Assets/Resources/Audio/Bosses/BossShield.wav"),

        ("Assets/Resources/Audio/Countdown.wav", "Assets/Resources/Audio/Hero/Countdown.wav"),
        ("Assets/Resources/Audio/Gem.wav", "Assets/Resources/Audio/Hero/Gem.wav"),
        ("Assets/Resources/Audio/InsertTower.wav", "Assets/Resources/Audio/Hero/InsertTower.wav"),
        ("Assets/Resources/Audio/LevelUp.wav", "Assets/Resources/Audio/Hero/LevelUp.wav"),
        ("Assets/Resources/Audio/SakeroLand.wav", "Assets/Resources/Audio/Hero/SakeroLand.wav"),
        ("Assets/Resources/Audio/SpawnTower.wav", "Assets/Resources/Audio/Hero/SpawnTower.wav"),
        ("Assets/Resources/Audio/Upgrade.wav", "Assets/Resources/Audio/Hero/Upgrade.wav"),
        ("Assets/Resources/Audio/UpgradeStat.wav", "Assets/Resources/Audio/Hero/UpgradeStat.wav"),
        ("Assets/Resources/Audio/Utility.wav", "Assets/Resources/Audio/Hero/Utility.wav"),
        ("Assets/Resources/Audio/UtilityReady.wav", "Assets/Resources/Audio/Hero/UtilityReady.wav"),

        ("Assets/Resources/Audio/clickSound.wav", "Assets/Resources/Audio/UI/clickSound.wav"),
        ("Assets/Resources/Audio/disabledClickSound.wav", "Assets/Resources/Audio/UI/disabledClickSound.wav"),
        ("Assets/Resources/Audio/hoverSound.wav", "Assets/Resources/Audio/UI/hoverSound.wav"),
        ("Assets/Resources/Audio/HoverTower.wav", "Assets/Resources/Audio/UI/HoverTower.wav"),
        ("Assets/Resources/Audio/SakeroSelect.wav", "Assets/Resources/Audio/UI/SakeroSelect.wav"),

        ("Assets/Resources/Audio/Battle - Armagedon.ogg", "Assets/Resources/Audio/Music/Battle - Armagedon.ogg"),
        ("Assets/Resources/Audio/Battle - Avenger.ogg", "Assets/Resources/Audio/Music/Battle - Avenger.ogg"),
        ("Assets/Resources/Audio/Boss - The Relentless Journey.ogg", "Assets/Resources/Audio/Music/Boss - The Relentless Journey.ogg"),
        ("Assets/Resources/Audio/arnodefacq-8-bit-leaving-yoshi-slow-105bpm-loopable-442981.mp3", "Assets/Resources/Audio/Music/arnodefacq-8-bit-leaving-yoshi-slow-105bpm-loopable-442981.mp3"),
        ("Assets/Resources/Audio/schematist-spirit-cross.mp3", "Assets/Resources/Audio/Music/schematist-spirit-cross.mp3"),

        ("Assets/Resources/Audio/270387__littlerobotsoundfactory__ambience_cave_00.wav", "Assets/Resources/Audio/Ambience/270387__littlerobotsoundfactory__ambience_cave_00.wav"),
        ("Assets/Resources/Audio/865116__mrniceandsweet__large-cave-ambience.wav", "Assets/Resources/Audio/Ambience/865116__mrniceandsweet__large-cave-ambience.wav"),
        ("Assets/Resources/Audio/30_Advection_Clean.wav", "Assets/Resources/Audio/Ambience/30_Advection_Clean.wav"),

        // --- Sprites -> Art/Sprites/<Category> ---
        ("Assets/Sprites/Boss HP bar.png", "Assets/Art/Sprites/Bosses/Boss HP bar.png"),
        ("Assets/Sprites/Boss_1.png", "Assets/Art/Sprites/Bosses/Boss_1.png"),
        ("Assets/Sprites/Boss_1_Projectile.png", "Assets/Art/Sprites/Bosses/Boss_1_Projectile.png"),
        ("Assets/Sprites/Boss_2.png", "Assets/Art/Sprites/Bosses/Boss_2.png"),
        ("Assets/Sprites/Boss_3.png", "Assets/Art/Sprites/Bosses/Boss_3.png"),

        ("Assets/Sprites/Debris_1.png", "Assets/Art/Sprites/Attackables/Debris_1.png"),
        ("Assets/Sprites/Debris_2.png", "Assets/Art/Sprites/Attackables/Debris_2.png"),
        ("Assets/Sprites/Debris_3.png", "Assets/Art/Sprites/Attackables/Debris_3.png"),
        ("Assets/Sprites/Enemy Projectile.png", "Assets/Art/Sprites/Attackables/Enemy Projectile.png"),
        ("Assets/Sprites/Enemy_1.png", "Assets/Art/Sprites/Attackables/Enemy_1.png"),
        ("Assets/Sprites/Enemy_2.png", "Assets/Art/Sprites/Attackables/Enemy_2.png"),

        ("Assets/Sprites/cursor.png", "Assets/Art/Sprites/Cursors/cursor.png"),
        ("Assets/Sprites/Cursor_blackhole.png", "Assets/Art/Sprites/Cursors/Cursor_blackhole.png"),
        ("Assets/Sprites/cursor_blizzard.png", "Assets/Art/Sprites/Cursors/cursor_blizzard.png"),
        ("Assets/Sprites/cursor_ice.png", "Assets/Art/Sprites/Cursors/cursor_ice.png"),
        ("Assets/Sprites/cursor_lightning.png", "Assets/Art/Sprites/Cursors/cursor_lightning.png"),
        ("Assets/Sprites/cursor_meteor.png", "Assets/Art/Sprites/Cursors/cursor_meteor.png"),
        ("Assets/Sprites/Cursor_stone.png", "Assets/Art/Sprites/Cursors/Cursor_stone.png"),
        ("Assets/Sprites/cursor_thunder.png", "Assets/Art/Sprites/Cursors/cursor_thunder.png"),
        ("Assets/Sprites/cursor_vortex.png", "Assets/Art/Sprites/Cursors/cursor_vortex.png"),

        ("Assets/Sprites/Bliss Icon.png", "Assets/Art/Sprites/Emotions/Bliss Icon.png"),
        ("Assets/Sprites/Bliss Icon_BG.png", "Assets/Art/Sprites/Emotions/Bliss Icon_BG.png"),
        ("Assets/Sprites/Boredom Icon.png", "Assets/Art/Sprites/Emotions/Boredom Icon.png"),
        ("Assets/Sprites/Boredom Icon_BG.png", "Assets/Art/Sprites/Emotions/Boredom Icon_BG.png"),
        ("Assets/Sprites/Rage Icon.png", "Assets/Art/Sprites/Emotions/Rage Icon.png"),
        ("Assets/Sprites/Rage Icon_BG.png", "Assets/Art/Sprites/Emotions/Rage Icon_BG.png"),
        ("Assets/Sprites/Resolve Icon.png", "Assets/Art/Sprites/Emotions/Resolve Icon.png"),
        ("Assets/Sprites/Resolve Icon_BG.png", "Assets/Art/Sprites/Emotions/Resolve Icon_BG.png"),
        ("Assets/Sprites/Serenity Icon.png", "Assets/Art/Sprites/Emotions/Serenity Icon.png"),
        ("Assets/Sprites/Serenity Icon_BG.png", "Assets/Art/Sprites/Emotions/Serenity Icon_BG.png"),
        ("Assets/Sprites/Zeal Icon.png", "Assets/Art/Sprites/Emotions/Zeal Icon.png"),
        ("Assets/Sprites/Zeal Icon_BG.png", "Assets/Art/Sprites/Emotions/Zeal Icon_BG.png"),

        ("Assets/Sprites/Ceiling.png", "Assets/Art/Sprites/Environment/Ceiling.png"),
        ("Assets/Sprites/Cliff.png", "Assets/Art/Sprites/Environment/Cliff.png"),
        ("Assets/Sprites/Ending Image.png", "Assets/Art/Sprites/Environment/Ending Image.png"),
        ("Assets/Sprites/Light.png", "Assets/Art/Sprites/Environment/Light.png"),

        ("Assets/Sprites/Ice Projectile.png", "Assets/Art/Sprites/Sakero/Ice Projectile.png"),
        ("Assets/Sprites/Lightning.png", "Assets/Art/Sprites/Sakero/Lightning.png"),
        ("Assets/Sprites/Meteor Projectile.png", "Assets/Art/Sprites/Sakero/Meteor Projectile.png"),
        ("Assets/Sprites/Sakero Section.png", "Assets/Art/Sprites/Sakero/Sakero Section.png"),
        ("Assets/Sprites/Sakero Upgrade Indicator.png", "Assets/Art/Sprites/Sakero/Sakero Upgrade Indicator.png"),
        ("Assets/Sprites/Sakero.png", "Assets/Art/Sprites/Sakero/Sakero.png"),
        ("Assets/Sprites/Star Projectile.png", "Assets/Art/Sprites/Sakero/Star Projectile.png"),
        ("Assets/Sprites/Stone Projectile.png", "Assets/Art/Sprites/Sakero/Stone Projectile.png"),
        ("Assets/Sprites/thundercloud.png", "Assets/Art/Sprites/Sakero/thundercloud.png"),

        ("Assets/Sprites/Arrow Section Upgrade.png", "Assets/Art/Sprites/TowerSections/Arrow Section Upgrade.png"),
        ("Assets/Sprites/Arrow Section.png", "Assets/Art/Sprites/TowerSections/Arrow Section.png"),
        ("Assets/Sprites/Arrow.png", "Assets/Art/Sprites/TowerSections/Arrow.png"),
        ("Assets/Sprites/Cannon Ball.png", "Assets/Art/Sprites/TowerSections/Cannon Ball.png"),
        ("Assets/Sprites/Cannon Section Upgrade.png", "Assets/Art/Sprites/TowerSections/Cannon Section Upgrade.png"),
        ("Assets/Sprites/Cannon Section.png", "Assets/Art/Sprites/TowerSections/Cannon Section.png"),
        ("Assets/Sprites/Copy Section.png", "Assets/Art/Sprites/TowerSections/Copy Section.png"),
        ("Assets/Sprites/Flail Head.png", "Assets/Art/Sprites/TowerSections/Flail Head.png"),
        ("Assets/Sprites/Flail Section Upgrade.png", "Assets/Art/Sprites/TowerSections/Flail Section Upgrade.png"),
        ("Assets/Sprites/Flail Section.png", "Assets/Art/Sprites/TowerSections/Flail Section.png"),
        ("Assets/Sprites/Knights Angel.png", "Assets/Art/Sprites/TowerSections/Knights Angel.png"),
        ("Assets/Sprites/Knights Demon.png", "Assets/Art/Sprites/TowerSections/Knights Demon.png"),
        ("Assets/Sprites/Knights Section Upgrade.png", "Assets/Art/Sprites/TowerSections/Knights Section Upgrade.png"),
        ("Assets/Sprites/Knights Section.png", "Assets/Art/Sprites/TowerSections/Knights Section.png"),
        ("Assets/Sprites/Knights.png", "Assets/Art/Sprites/TowerSections/Knights.png"),
        ("Assets/Sprites/Missile.png", "Assets/Art/Sprites/TowerSections/Missile.png"),
        ("Assets/Sprites/Spear Head.png", "Assets/Art/Sprites/TowerSections/Spear Head.png"),
        ("Assets/Sprites/Spear Section Icon.png", "Assets/Art/Sprites/TowerSections/Spear Section Icon.png"),
        ("Assets/Sprites/Spear Section Upgrade.png", "Assets/Art/Sprites/TowerSections/Spear Section Upgrade.png"),
        ("Assets/Sprites/Spear Section.png", "Assets/Art/Sprites/TowerSections/Spear Section.png"),
        ("Assets/Sprites/Sword Head.png", "Assets/Art/Sprites/TowerSections/Sword Head.png"),
        ("Assets/Sprites/Trebuchet Ball.png", "Assets/Art/Sprites/TowerSections/Trebuchet Ball.png"),
        ("Assets/Sprites/Trident Head.png", "Assets/Art/Sprites/TowerSections/Trident Head.png"),
        ("Assets/Sprites/Trident Projectile.png", "Assets/Art/Sprites/TowerSections/Trident Projectile.png"),
        ("Assets/Sprites/Trident Section Icon.png", "Assets/Art/Sprites/TowerSections/Trident Section Icon.png"),
        ("Assets/Sprites/Trident Section Upgrade.png", "Assets/Art/Sprites/TowerSections/Trident Section Upgrade.png"),
        ("Assets/Sprites/Trident Section.png", "Assets/Art/Sprites/TowerSections/Trident Section.png"),
        ("Assets/Sprites/Water Ball.png", "Assets/Art/Sprites/TowerSections/Water Ball.png"),
        ("Assets/Sprites/Whirlwind Section Upgrade.png", "Assets/Art/Sprites/TowerSections/Whirlwind Section Upgrade.png"),
        ("Assets/Sprites/Whirlwind Section.png", "Assets/Art/Sprites/TowerSections/Whirlwind Section.png"),
        ("Assets/Sprites/Wind Slice.png", "Assets/Art/Sprites/TowerSections/Wind Slice.png"),
        ("Assets/Sprites/Wind.png", "Assets/Art/Sprites/TowerSections/Wind.png"),

        ("Assets/Sprites/Button.png", "Assets/Art/Sprites/UI/Button.png"),
        ("Assets/Sprites/Button_Disabled.png", "Assets/Art/Sprites/UI/Button_Disabled.png"),
        ("Assets/Sprites/Button_Hovered.png", "Assets/Art/Sprites/UI/Button_Hovered.png"),
        ("Assets/Sprites/Button_Tree.png", "Assets/Art/Sprites/UI/Button_Tree.png"),
        ("Assets/Sprites/Dialogue Continue.png", "Assets/Art/Sprites/UI/Dialogue Continue.png"),
        ("Assets/Sprites/Menu Buttons Disabled.png", "Assets/Art/Sprites/UI/Menu Buttons Disabled.png"),
        ("Assets/Sprites/Menu Buttons Green.png", "Assets/Art/Sprites/UI/Menu Buttons Green.png"),
        ("Assets/Sprites/Menu Buttons.png", "Assets/Art/Sprites/UI/Menu Buttons.png"),
        ("Assets/Sprites/Menu Buttons_Hovered.png", "Assets/Art/Sprites/UI/Menu Buttons_Hovered.png"),
        ("Assets/Sprites/Panel.png", "Assets/Art/Sprites/UI/Panel.png"),
        ("Assets/Sprites/Upgrade_button.png", "Assets/Art/Sprites/UI/Upgrade_button.png"),
        ("Assets/Sprites/Upgrade_button_Disabled.png", "Assets/Art/Sprites/UI/Upgrade_button_Disabled.png"),
        ("Assets/Sprites/Upgrade_button_Hovered.png", "Assets/Art/Sprites/UI/Upgrade_button_Hovered.png"),
    };

    private static readonly string[] PotentiallyEmptyScriptFolders =
    {
        "Tower/Shared",
        "Tower/Sakero/Effects",
        "Tower/TowerSections/Combat",
        "Tower/TowerSections/Projectiles",
        "Tower/TowerSections/Effects"
    };

    private static readonly string[] PotentiallyEmptyAssetFolders =
    {
        "Assets/Datas/Debris",
        "Assets/Datas/Enemy",
        "Assets/Datas/Tower Section",
        "Assets/Datas/Wands",
        "Assets/Datas",
        "Assets/Prefabs/Abyss Bosses",
        "Assets/Prefabs/Audio Prefabs",
        "Assets/Prefabs/Tower Sections",
        "Assets/Sprites"
    };

    [MenuItem("Tools/Project Organizer/1. Preview Full Project Reorganization")]
    public static void PreviewAll()
    {
        string scriptsRoot = DetectScriptsRoot();
        int scriptMoves = 0;
        int assetMoves = 0;

        Debug.Log($"[ProjectOrganizer] === DRY RUN (Scripts root: {scriptsRoot}) ===");

        foreach (var kvp in ScriptMoves)
        {
            string currentPath = FindScriptPath(kvp.Key, scriptsRoot);
            if (string.IsNullOrEmpty(currentPath))
                continue;

            string targetPath = $"{scriptsRoot}/{kvp.Value}/{kvp.Key}.cs";
            if (NormalizePath(currentPath) != NormalizePath(targetPath))
            {
                Debug.Log($"[Script] {currentPath}  -->  {targetPath}");
                scriptMoves++;
            }
        }

        foreach (var move in AssetMoves)
        {
            if (AssetExists(move.Source) && !AssetExists(move.Target))
            {
                Debug.Log($"[Asset] {move.Source}  -->  {move.Target}");
                assetMoves++;
            }
        }

        Debug.Log($"[ProjectOrganizer] Preview complete: {scriptMoves} scripts + {assetMoves} assets ready to move.");
    }

    [MenuItem("Tools/Project Organizer/2. Organize Entire Project (Scripts + Assets)")]
    public static void OrganizeEntireProject()
    {
        bool confirmed = EditorUtility.DisplayDialog(
            "Organize Entire Unity Project",
            "This will safely reorganize your Scripts, ScriptableObjects (Datas), Prefabs, Sprites, Audio, Materials, Fonts, and Settings using AssetDatabase.MoveAsset (preserving all .meta GUIDs).\n\nAll SFX clips remain inside Assets/Resources/Audio/ subfolders so AudioLibrary keeps working.\n\nTip: Commit to Git or back up your project first.\n\nProceed?",
            "Organize Everything",
            "Cancel"
        );

        if (!confirmed)
            return;

        RunScriptMoves(out int sMoved, out int sSkipped, out int sErrors);
        RunAssetMoves(out int aMoved, out int aSkipped, out int aErrors);

        AssetDatabase.Refresh();
        Debug.Log(
            $"[ProjectOrganizer] Full reorganization complete! " +
            $"Scripts moved: {sMoved} (skipped: {sSkipped}, errors: {sErrors}) | " +
            $"Assets moved: {aMoved} (skipped: {aSkipped}, errors: {aErrors})."
        );
    }

    [MenuItem("Tools/Project Organizer/3. Organize Scripts Only")]
    public static void OrganizeScriptsOnly()
    {
        if (!EditorUtility.DisplayDialog(
                "Organize Scripts Only",
                "Move matching scripts inside Assets/Scripts using AssetDatabase.MoveAsset?",
                "Organize Scripts",
                "Cancel"))
        {
            return;
        }

        RunScriptMoves(out int moved, out int skipped, out int errors);
        AssetDatabase.Refresh();
        Debug.Log($"[ProjectOrganizer] Scripts done! Moved: {moved}, Skipped: {skipped}, Errors: {errors}.");
    }

    [MenuItem("Tools/Project Organizer/4. Organize Non-Script Assets Only")]
    public static void OrganizeAssetsOnly()
    {
        if (!EditorUtility.DisplayDialog(
                "Organize Non-Script Assets Only",
                "Move Datas, Prefabs, Sprites, Audio, Fonts, Materials, and Settings using AssetDatabase.MoveAsset?",
                "Organize Assets",
                "Cancel"))
        {
            return;
        }

        RunAssetMoves(out int moved, out int skipped, out int errors);
        AssetDatabase.Refresh();
        Debug.Log($"[ProjectOrganizer] Assets done! Moved: {moved}, Skipped: {skipped}, Errors: {errors}.");
    }

    private static void RunScriptMoves(out int moved, out int skipped, out int errors)
    {
        string scriptsRoot = DetectScriptsRoot();
        moved = 0;
        skipped = 0;
        errors = 0;

        var pendingMoves = new List<(string Source, string Target)>();

        foreach (var kvp in ScriptMoves)
        {
            string currentPath = FindScriptPath(kvp.Key, scriptsRoot);
            if (string.IsNullOrEmpty(currentPath))
            {
                skipped++;
                continue;
            }

            string targetFolder = $"{scriptsRoot}/{kvp.Value}";
            string targetPath = $"{targetFolder}/{kvp.Key}.cs";

            if (NormalizePath(currentPath) == NormalizePath(targetPath))
            {
                skipped++;
                continue;
            }

            EnsureFolderExists(targetFolder);
            pendingMoves.Add((currentPath, targetPath));
        }

        // Refresh so Unity registers all newly created folders before moving assets into them.
        AssetDatabase.Refresh();

        foreach (var move in pendingMoves)
        {
            string error = AssetDatabase.MoveAsset(move.Source, move.Target);
            if (string.IsNullOrEmpty(error))
                moved++;
            else
            {
                Debug.LogError($"[ProjectOrganizer] Failed to move {move.Source} -> {move.Target}: {error}");
                errors++;
            }
        }

        foreach (string relFolder in PotentiallyEmptyScriptFolders)
            DeleteFolderIfEmpty($"{scriptsRoot}/{relFolder}");
    }

    private static void RunAssetMoves(out int moved, out int skipped, out int errors)
    {
        moved = 0;
        skipped = 0;
        errors = 0;

        var pendingMoves = new List<(string Source, string Target)>();

        foreach (var move in AssetMoves)
        {
            if (!AssetExists(move.Source) || AssetExists(move.Target))
            {
                skipped++;
                continue;
            }

            string targetFolder = NormalizePath(Path.GetDirectoryName(move.Target));
            EnsureFolderExists(targetFolder);
            pendingMoves.Add((move.Source, move.Target));
        }

        // Refresh so Unity registers all newly created folders before moving assets into them.
        AssetDatabase.Refresh();

        foreach (var move in pendingMoves)
        {
            string error = AssetDatabase.MoveAsset(move.Source, move.Target);
            if (string.IsNullOrEmpty(error))
                moved++;
            else
            {
                Debug.LogError($"[ProjectOrganizer] Failed to move {move.Source} -> {move.Target}: {error}");
                errors++;
            }
        }

        foreach (string folder in PotentiallyEmptyAssetFolders)
            DeleteFolderIfEmpty(folder);
    }

    private static string DetectScriptsRoot()
    {
        if (AssetDatabase.IsValidFolder(DefaultScriptsRoot))
            return DefaultScriptsRoot;

        string[] guids = AssetDatabase.FindAssets("GameManager t:MonoScript");
        foreach (string guid in guids)
        {
            string path = NormalizePath(AssetDatabase.GUIDToAssetPath(guid));
            if (path.EndsWith("/Core/GameManager.cs"))
                return path.Substring(0, path.Length - "/Core/GameManager.cs".Length);
        }

        return DefaultScriptsRoot;
    }

    private static string FindScriptPath(string scriptName, string scriptsRoot)
    {
        string[] guids = AssetDatabase.FindAssets($"{scriptName} t:MonoScript", new[] { scriptsRoot });
        foreach (string guid in guids)
        {
            string path = NormalizePath(AssetDatabase.GUIDToAssetPath(guid));
            if (Path.GetFileNameWithoutExtension(path) == scriptName)
                return path;
        }

        return null;
    }

    private static bool AssetExists(string assetPath)
    {
        return !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(assetPath));
    }

    private static void EnsureFolderExists(string assetFolderPath)
    {
        string normalized = NormalizePath(assetFolderPath);
        if (AssetDatabase.IsValidFolder(normalized))
            return;

        string[] parts = normalized.Split('/');
        string current = parts[0];

        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static void DeleteFolderIfEmpty(string assetFolderPath)
    {
        if (!AssetDatabase.IsValidFolder(assetFolderPath))
            return;

        string projectRoot = Path.GetDirectoryName(Application.dataPath);
        string diskPath = Path.Combine(projectRoot, assetFolderPath);

        if (!Directory.Exists(diskPath))
            return;

        foreach (string file in Directory.GetFiles(diskPath, "*", SearchOption.AllDirectories))
        {
            if (!file.EndsWith(".meta"))
                return;
        }

        AssetDatabase.DeleteAsset(assetFolderPath);
    }

    private static string NormalizePath(string path)
    {
        return path.Replace("\\", "/").TrimEnd('/');
    }
}
#endif