using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CUE4Parse.UE4.Assets.Exports;
using CUE4Parse.UE4.Assets.Exports.Engine;
using CUE4Parse.UE4.Assets.Exports.StaticMesh;
using CUE4Parse.UE4.Assets.Exports.Texture;
using CUE4Parse.UE4.Assets.Objects;
using CUE4Parse.UE4.Objects.Core.i18N;
using CUE4Parse.UE4.Objects.GameplayTags;
using CUE4Parse.UE4.Objects.UObject;
using CUE4Parse.Utils;
using FortnitePorting.Application;
using FortnitePorting.Exporting.Custom;
using FortnitePorting.Extensions;
using FortnitePorting.Framework;
using FortnitePorting.Models.Assets.Asset;
using FortnitePorting.Models.Assets.Base;
using FortnitePorting.Models.Assets.Custom;
using FortnitePorting.Models.Assets.Loading;
using FortnitePorting.Models.Assets.Loading.Bulk;
using FortnitePorting.Shared.Extensions;
using SkiaSharp;

namespace FortnitePorting.Services;

public partial class AssetLoaderService : ObservableObject, IService, IResettable
{
    [ObservableProperty] private AssetLoader? _activeLoader;
    [ObservableProperty] private ReadOnlyObservableCollection<BaseAssetItem> _activeCollection = new([]);

    public const int DefaultMaxParallelIconLoads = 10;
    private SemaphoreSlim _iconLoadSemaphore = new(DefaultMaxParallelIconLoads, DefaultMaxParallelIconLoads);

    public SemaphoreSlim IconLoadSemaphore => Volatile.Read(ref _iconLoadSemaphore);

    public void SetMaxParallelIconLoads(int maxParallelLoads)
    {
        var semaphoreCount = Math.Max(1, maxParallelLoads);
        Interlocked.Exchange(ref _iconLoadSemaphore, new SemaphoreSlim(semaphoreCount, semaphoreCount));
    }
    
    public List<AssetLoaderCategory> Categories { get; set; } =
    [
        new(EAssetCategory.Cosmetics)
        {
            Loaders = 
            [
                new AssetLoader(EExportType.Outfit)
                {
                    ClassNames = ["AthenaCharacterItemDefinition"],
                    HideNames = ["_NPC", "_TBD", "CID_VIP", "_Creative", "_SG"],
                    DisallowedNames = ["Bean_", "BeanCharacter"],
                    PlaceholderIconPath = "FortniteGame/Content/Athena/Prototype/Textures/T_Placeholder_Item_Outfit",
                    LoadHiddenAssets = true,
                    LowResIconHandler = asset =>
                    {
                        var previewImage = AssetLoader.GetLowResIconPath(asset);
                        if (previewImage is null && asset.TryGetValue(out UObject hero, "HeroDefinition"))
                            previewImage = AssetLoader.GetLowResIconPath(hero);

                        return previewImage;
                    },
                    HighResIconHandler = asset =>
                    {
                        var previewImage = AssetLoader.GetHighResIconPath(asset);
                        if (previewImage is null && asset.TryGetValue(out UObject hero, "HeroDefinition"))
                            previewImage = AssetLoader.GetHighResIconPath(hero);

                        return previewImage;
                    }
                },
                new AssetLoader(EExportType.Backpack)
                {
                    ClassNames = ["AthenaBackpackItemDefinition"],
                    HideNames = ["_STWHeroNoDefaultBackpack", "_TEST", "Dev_", "_NPC", "_TBD", "ChaosCloth"]
                },
                new AssetLoader(EExportType.Pickaxe)
                {
                    ClassNames = ["AthenaPickaxeItemDefinition"],
                    HideNames = ["Dev_", "TBD_"],
                    LowResIconHandler = asset =>
                    {
                        var previewImage = AssetLoader.GetLowResIconPath(asset);
                        if ((previewImage is null || previewImage.Contains("Placeholder", StringComparison.OrdinalIgnoreCase)) && asset.TryGetValue(out UObject weapon, "WeaponDefinition"))
                            previewImage = AssetLoader.GetLowResIconPath(weapon);

                        return previewImage;
                    },
                    HighResIconHandler = asset =>
                    {
                        var previewImage = AssetLoader.GetHighResIconPath(asset);
                        if ((previewImage is null || previewImage.Contains("Placeholder", StringComparison.OrdinalIgnoreCase)) && asset.TryGetValue(out UObject weapon, "WeaponDefinition"))
                            previewImage = AssetLoader.GetHighResIconPath(weapon);

                        return previewImage;
                    }
                },
                new AssetLoader(EExportType.Glider)
                {
                    ClassNames = ["AthenaGliderItemDefinition"]
                },
                new AssetLoader(EExportType.Pet)
                {
                    ClassNames = ["AthenaPetCarrierItemDefinition"]
                },
                new AssetLoader(EExportType.Toy)
                {
                    ClassNames = ["AthenaToyItemDefinition"]
                },
                new AssetLoader(EExportType.Emoticon)
                {
                    ClassNames = ["AthenaEmojiItemDefinition"],
                    HideNames = ["Emoji_100APlus"]
                },
                new AssetLoader(EExportType.Spray)
                {
                    ClassNames = ["AthenaSprayItemDefinition"],
                    HideNames = ["SPID_000", "SPID_001"]
                },
                new AssetLoader(EExportType.Banner)
                {
                    ClassNames = ["FortHomebaseBannerIconItemDefinition"],
                    HideRarity = true
                },
                new AssetLoader(EExportType.LoadingScreen)
                {
                    ClassNames = ["AthenaLoadingScreenItemDefinition"]
                },
                new AssetLoader(EExportType.Emote)
                {
                    ClassNames = ["AthenaDanceItemDefinition"],
                    HideNames = ["_CT", "_NPC", "_Sync", "_Follower", "_Owned", "Sprout"],
                    LoadHiddenAssets = true
                },
                new AssetLoader(EExportType.SideKick)
                {
                    ClassNames = ["CosmeticCompanionItemDefinition"],
                    HideNames = ["Companion_SitPlant_PerfTest", "Companion_TestCompanion2_Mutable", "Companion_Placeholder"],
                    CustomAssets = 
                    [
                        new CustomAsset
                        {
                            Name = "Oshawott",
                            Description = "ASHASHASHOWATSHAASHHASHOWSHAHSHWOSGAHWHSHAWATTOSHAGWSHA",
                            IconBitmap = SKBitmap.Decode(Avalonia.Platform.AssetLoader.Open(new Uri("avares://FortnitePorting/Assets/Custom/Oshawott/T_Oshawott-L.png"))),
                            Mesh = new MeshDefinition
                            {
                                Path = "Assets/Custom/Oshawott/Oshawott.uemodel",
                                Materials = 
                                [
                                    new MaterialDefinition
                                    {
                                        Name = "MijumaruEyeNl",
                                        Textures = 
                                        [
                                            new TextureDefinition
                                            {
                                                Path = "Assets/Custom/Oshawott/MijumaruEyeNl.png",
                                                Slot = "Diffuse"
                                            }
                                        ]
                                    },
                                    new MaterialDefinition
                                    {
                                        Name = "MijumaruBodyNl",
                                        Textures = 
                                        [
                                            new TextureDefinition
                                            {
                                                Path = "Assets/Custom/Oshawott/MijumaruBodyNl.png",
                                                Slot = "Diffuse"
                                            }
                                        ]
                                    },
                                    new MaterialDefinition
                                    {
                                        Name = "MijumaruMouthNl",
                                        Textures = 
                                        [
                                            new TextureDefinition
                                            {
                                                Path = "Assets/Custom/Oshawott/MijumaruMouthNl.png",
                                                Slot = "Diffuse"
                                            }
                                        ]
                                    }
                                ]
                            }
                        }
                    ],
                },
                new AssetLoader(EExportType.Kicks)
                {
                    ClassNames = ["CosmeticShoesItemDefinition"],
                    GameplayTagHandler = asset =>
                    {
                        var tags = AssetLoader.GetGameplayTags(asset);
                        
                        FName? variantTag = null;
                        if (asset.TryGetValue<UObject[]>(out var characterPart, "CharacterParts")
                            && characterPart[0].TryGetValue<UScriptArray>(out var partDataList, "CosmeticPartDataList")
                            && partDataList.Properties[0].GetValue<FInstancedStruct>().NonConstStruct
                                .TryGetValue<FStructFallback[]>(out var skelMeshes, "SkeletalMeshParameters"))
                        {
                            variantTag = new FName("Baked");
                        }
                        else
                        {
                            variantTag = new FName("Mutable");
                        }
                        
                        var newTags = new List<FGameplayTag> { new(variantTag.Value) };
                        newTags.AddRangeIfNotNull(tags?.GameplayTags);

                        return new FGameplayTagContainer(newTags.ToArray());
                    }
                },
                new AssetLoader(EExportType.Wrap)
                {
                    ClassNames = ["AthenaItemWrapDefinition"]
                }
            ]
        },
        new(EAssetCategory.Creative)
        {
            Loaders = 
            [
                new AssetLoader(EExportType.Prop)
                {
                    ClassNames = ["FortPlaysetPropItemDefinition"],
                    HideRarity = true,
                    HidePredicate = (loader, asset, name) =>
                    {
                        if (loader.FilteredAssetBag.Contains(name)) return true;
                        loader.FilteredAssetBag.Add(name);
                        return false;
                    },
                    AddStyleHandler = (loader, asset, name) =>
                    {
                        var path = asset.GetPathName();
                        loader.StyleDictionary.TryAdd(name, []);
                        loader.StyleDictionary[name].Add(path);
                    }
                },
                new AssetLoader(EExportType.Prefab)
                {
                    ClassNames = ["FortPlaysetItemDefinition"],
                    HideNames = ["Device", "PID_Playset", "PID_MapIndicator", "SpikyStadium", "PID_StageLight", "PID_Temp_Island",
                                "PID_LimeEmptyPlot", "PID_Townscaper", "JunoPlotPlaysetItemDefintion", "LME",
                                "PID_ObstacleCourse", "MW_"],
                    HideRarity = true,
                    GameplayTagHandler = asset =>
                    {
                        var tagsHelper = asset.GetOrDefault<FStructFallback?>("CreativeTagsHelper");
                        var tags = tagsHelper?.GetOrDefault<FName[]>("CreativeTags") ?? [];
                        var gameplayTags = tags.Select(tag => new FGameplayTag(tag)).ToArray();
                        return new FGameplayTagContainer(gameplayTags);
                    }
                }
            ]
        },
        new(EAssetCategory.Gameplay)
        {
            Loaders = 
            [
                new AssetLoader(EExportType.Item)
                {
                    ClassNames = ["AthenaGadgetItemDefinition", "FortWeaponRangedItemDefinition", 
                        "FortWeaponMeleeItemDefinition", "FortCreativeWeaponMeleeItemDefinition", 
                        "FortCreativeWeaponRangedItemDefinition", "FortWeaponMeleeDualWieldItemDefinition"],
                    HideNames = ["_Harvest", "Weapon_Pickaxe_", "Weapons_Pickaxe_", "Dev_WID", "Juno"],
                    HidePredicate = (loader, asset, name) =>
                    {
                        if (loader.FilteredAssetBag.Contains(name)) return true;
                        loader.FilteredAssetBag.Add(name);
                        return false;
                    },
                    AddStyleHandler = (loader, asset, name) =>
                    {
                        var path = asset.GetPathName();
                        loader.StyleDictionary.TryAdd(name, []);
                        loader.StyleDictionary[name].Add(path);
                    }
                },
                new AssetLoader(EExportType.WeaponMod)
                {
                    ManuallyDefinedAssetsFactory = () =>
                    {
                        string[] weaponModClasses = ["FortWeaponModItemDefinition", "FortWeaponModItemDefinitionMagazine", "FortWeaponModItemDefinitionOptic"];
                        var weaponModTable = UEParse.Provider.LoadPackageObject<UDataTable>("WeaponMods/DataTables/WeaponModOverrideData");
                        var assetDatas = UEParse.AssetRegistry.Where(data => weaponModClasses.Contains(data.AssetClass.Text));

                        var weaponModAssets = new List<ManuallyDefinedAsset>();
                        var alreadyAddedNames = new HashSet<string>();
                        foreach (var assetData in assetDatas)
                        {
                            if (!UEParse.Provider.TryLoadPackageObject(assetData.ObjectPath, out var asset)) continue;

                            var iconPath = AssetLoader.GetIconPath(asset);
                            if (iconPath is null) continue;

                            var tag = asset.GetOrDefault<FGameplayTag>("PluginTuningTag").ToString();

                            var defaultModData = asset.GetOrDefault<FStructFallback?>("DefaultModData");
                            var mainModMeshData = defaultModData?.GetOrDefault<FStructFallback?>("MeshData");
                            var mainModMesh = mainModMeshData?.GetOrDefault<UStaticMesh?>("ModMesh");

                            var addedOverrides = false;
                            foreach (var weaponModData in weaponModTable.RowMap.Values)
                            {
                                var weaponModTag = weaponModData.GetOrDefault<FGameplayTag>("ModTag").ToString();
                                if (!tag.Equals(weaponModTag)) continue;

                                var modMeshData = weaponModData.GetOrDefault<FStructFallback>("ModMeshData");
                                var modMesh = modMeshData.GetOrDefault<UStaticMesh?>("ModMesh");
                                modMesh ??= mainModMesh;
                                if (modMesh is null) continue;

                                var name = modMesh.Name;
                                if (alreadyAddedNames.Contains(name)) continue;

                                weaponModAssets.Add(new ManuallyDefinedAsset
                                {
                                    Name = name,
                                    AssetPath = modMesh.GetPathName(),
                                    IconPath = iconPath
                                });
                                alreadyAddedNames.Add(name);
                                addedOverrides = true;
                            }

                            if (mainModMesh is not null && !addedOverrides)
                            {
                                weaponModAssets.Add(new ManuallyDefinedAsset
                                {
                                    Name = mainModMesh.Name,
                                    AssetPath = mainModMesh.GetPathName(),
                                    IconPath = iconPath
                                });
                            }
                        }

                        return weaponModAssets.ToArray();
                    }
                },
                new AssetLoader(EExportType.Build)
                {
                    ManuallyDefinedAssetsFactory = () => BuildingAssets.All,
                    HideRarity = true
                },
                new AssetLoader(EExportType.Resource)
                {
                    ClassNames = ["FortIngredientItemDefinition", "FortResourceItemDefinition"],
                    HideNames = ["SurvivorItemData", "OutpostUpgrade_StormShieldAmplifier"]
                },
                new AssetLoader(EExportType.Trap)
                {
                    ClassNames = ["FortTrapItemDefinition"],
                    HideNames = ["TID_Creative", "TID_Floor_Minigame_Trigger_Plate"],
                    HidePredicate = (loader, asset, name) =>
                    {
                        if (loader.FilteredAssetBag.Contains(name)) return true;
                        loader.FilteredAssetBag.Add(name);
                        return false;
                    }
                    
                },
                new AssetLoader(EExportType.Vehicle)
                {
                    ClassNames = ["FortVehicleItemDefinition"],
                    LowResIconHandler = asset => asset.GetVehicleIconPath("Icon", "SmallPreviewImage"),
                    HighResIconHandler = asset => asset.GetVehicleIconPath("Icon", "LargePreviewImage"),
                    DisplayNameHandler = asset => asset.GetVehicleMetadata<FText>("DisplayName", "ItemName")?.Text,
                    HideRarity = true,
                    
                },
                new AssetLoader(EExportType.Wildlife)
                {
                    ManuallyDefinedAssetsFactory = () =>
                    [
                        new ManuallyDefinedAsset
                        {
                            Name = "Llama",
                            AssetPath = "/Labrador/Meshes/Labrador_Mammal",
                            IconPath = "FortniteGame/Content/UI/Foundation/Textures/Icons/Athena/T-T-Icon-BR-SM-Athena-SupplyLlama-01"
                        },
                        new ManuallyDefinedAsset
                        {
                            Name = "Boar",
                            AssetPath = "/Irwin/AI/Prey/Burt/Meshes/Burt_Mammal",
                            IconPath = "/Irwin/Icons/T-Icon-Fauna-Boar"
                        },
                        new ManuallyDefinedAsset
                        {
                            Name = "Chicken",
                            AssetPath = "/Irwin/AI/Prey/Nug/Meshes/Nug_Bird",
                            IconPath = "/Irwin/Icons/T-Icon-Fauna-Chicken"
                        },
                        new ManuallyDefinedAsset
                        {
                            Name = "Zombie Chicken",
                            AssetPath = "/NugZ/Meshes/Chicken_Zombie_Bird",
                            IconPath = "/NugZ/Icons/T-T-Icon-BR-ChickenZombieFauna"
                        },
                        new ManuallyDefinedAsset
                        {
                            Name = "Klombo",
                            AssetPath = "FortniteGame/Plugins/GameFeatures/Juno/JunoCreature_ButterCakeMamma/Content/SkeletalMesh/Butter_Cake_Mammal",
                            IconPath = "FortniteGame/Plugins/GameFeatures/Juno/JunoCreature_ButterCakeMamma/Content/Textures/T-T-Icon-BR-ButterCake"
                        },
                        new ManuallyDefinedAsset
                        {
                            Name = "Frog",
                            AssetPath = "/Irwin/AI/Simple/Smackie/Meshes/Smackie_Amphibian",
                            IconPath = "/Irwin/Icons/T-Icon-Fauna-Frog"
                        },
                        new ManuallyDefinedAsset
                        {
                            Name = "Crow",
                            AssetPath = "/Irwin/AI/Prey/Crow/Meshes/Crow_Bird",
                            IconPath = "/Irwin/Icons/T-Icon-Fauna-Crow"
                        },
                        new ManuallyDefinedAsset
                        {
                            Name = "Raptor",
                            AssetPath = "/Irwin/AI/Predators/Robert/Meshes/Jungle_Raptor_Fauna",
                            IconPath = "/Irwin/Icons/T-Icon-Fauna-JungleRaptor"
                        },
                        new ManuallyDefinedAsset
                        {
                            Name = "Wolf",
                            AssetPath = "/Irwin/AI/Predators/Grandma/Meshes/Grandma_Mammal",
                            IconPath = "/Irwin/Icons/T-Icon-Fauna-Wolf"
                        },
                        new ManuallyDefinedAsset
                        {
                            Name = "Swarmer",
                            AssetPath = "/ProtoSwarm/Assets/TidalCrane_Swarmer/Meshes/TidalCrane_Swarmer_Creature",
                            IconPath = "/ProtoSwarm/NPCs/Swarm/TidalCrane_Swarm_Base/Icon/T_Icon_BR_TidalCrane_Swarmer"
                        },
                        new ManuallyDefinedAsset
                        {
                            Name = "Bomber",
                            AssetPath = "/ProtoSwarm/Assets/TidalCrane_Brute/Meshes/TidalCrane_Brute_Creature",
                            IconPath = "/ProtoSwarm/Assets/UI/Icons/T_Icon_BR_TidalCrane_Brute"
                        },
                        new ManuallyDefinedAsset
                        {
                            Name = "Roly Poly",
                            AssetPath = "/BouncyBug/Assets/Meshes/RolyPoly_TidalCrane_Creature",
                            IconPath = "/BouncyBug/UI/Texture/T_UI_Ping_RolyPoly"
                        },
                        new ManuallyDefinedAsset
                        {
                            Name = "Swarm Queen",
                            AssetPath = "/TidalCrane_Swarm_Boss/Assets/Meshes/TidalCrane_Boss_Creature",
                            IconPath = "/TidalCrane_Swarm_Boss/Gameplay/Icon/T_Icon_BR_BugQueen"
                        }
                    ],
                    HideRarity = true
                },
                new AssetLoader(EExportType.Sprite)
                {
                    ClassNames = ["ExtractableItemDefinition"],
                    LoadHiddenAssets = true,
                    HidePredicate = (loader, asset, name) =>
                    {
                        var parentDef = asset.GetOrDefault<FSoftObjectPath?>("ParentExtractableDefinition");
                        return parentDef is not null;
                    },
                    AddStyleHandler = (loader, asset, name) =>
                    {
                        var parentDefPath = asset.GetOrDefault<FSoftObjectPath>("ParentExtractableDefinition");

                        var key = asset.Name;
                        if (parentDefPath.TryLoad(out var parentDef))
                            key = parentDef.Name;

                        var path = asset.GetPathName();
                        loader.StyleDictionary.TryAdd(key, []);
                        loader.StyleDictionary[key].Add(path);
                    }
                },
            ]
        },
        new(EAssetCategory.Festival)
        {
            Loaders = 
            [
                new AssetLoader(EExportType.FestivalGuitar)
                {
                    ClassNames = ["SparksGuitarItemDefinition"]
                },
                new AssetLoader(EExportType.FestivalBass)
                {
                    ClassNames = ["SparksBassItemDefinition"]
                },
                new AssetLoader(EExportType.FestivalKeytar)
                {
                    ClassNames = ["SparksKeyboardItemDefinition"]
                },
                new AssetLoader(EExportType.FestivalDrum)
                {
                    ClassNames = ["SparksDrumItemDefinition"]
                },
                new AssetLoader(EExportType.FestivalMic)
                {
                    ClassNames = ["SparksMicItemDefinition"]
                },
            ]
        },
        new (EAssetCategory.Lego)
         {
             Loaders = 
             [
                 new AssetLoader(EExportType.LegoOutfit)
                 {
                     ClassNames = ["JunoAthenaCharacterItemOverrideDefinition"],
                     LowResIconHandler = asset =>
                     {
                         var meshSchema = asset.GetAnyOrDefault<UObject?>("AssembledMeshSchema", "LowDetailsAssembledMeshSchema");
                         if (meshSchema is null) return null;

                         var additionalDatas = meshSchema.GetOrDefault("AdditionalData", Array.Empty<FInstancedStruct>());
                         foreach (var additionalData in additionalDatas)
                         {
                             var previewImage = additionalData.NonConstStruct?.GetObjectPath("SmallPreviewImage", "LargePreviewImage");
                             if (previewImage is not null) return previewImage;
                         }

                         return null;
                     },
                     HighResIconHandler = asset =>
                     {
                         var meshSchema = asset.GetAnyOrDefault<UObject?>("AssembledMeshSchema", "LowDetailsAssembledMeshSchema");
                         if (meshSchema is null) return null;

                         var additionalDatas = meshSchema.GetOrDefault("AdditionalData", Array.Empty<FInstancedStruct>());
                         foreach (var additionalData in additionalDatas)
                         {
                             var previewImage = additionalData.NonConstStruct?.GetObjectPath("LargePreviewImage", "SmallPreviewImage");
                             if (previewImage is not null) return previewImage;
                         }

                         return null;
                     },
                     DisplayNameHandler = asset =>
                     {
                         var baseItemDefinition = asset.GetOrDefault<UObject?>("BaseAthenaCharacterItemDefinition");
                         return baseItemDefinition?.GetAnyOrDefault<FText?>("DisplayName", "ItemName")?.Text ?? asset.Name;
                     },
                     DescriptionHandler = asset =>
                     {
                         var baseItemDefinition = asset.GetOrDefault<UObject?>("BaseAthenaCharacterItemDefinition");
                         return baseItemDefinition?.GetAnyOrDefault<FText?>("Description", "ItemDescription")?.Text ?? "No description.";
                     },
                     GameplayTagHandler = asset =>
                     {
                         var baseItemDefinition = asset.GetOrDefault<UObject?>("BaseAthenaCharacterItemDefinition");
                         var tags = AssetLoader.GetGameplayTags(baseItemDefinition);

                         if (!asset.TryGetValue(out UObject ams, "AssembledMeshSchema")) return tags;

                         FName? variantTag = null;
                         if (ams.TryGetValue(out FSoftObjectPath[] meshes, "SkeletalMeshes") && meshes.Length > 0)
                         {
                             variantTag = new FName("Baked");
                         }
                         else if (TryGetDatalessCoiDescriptor(ams, out var descriptor)
                                  && HasValidSkeletalMeshParameter(descriptor))
                         {
                             variantTag = new FName("Dataless");
                         }
                         else
                         {
                             variantTag = new FName("Mutable");
                         }

                         var newTags = new List<FGameplayTag> { new(variantTag.Value) };
                         newTags.AddRangeIfNotNull(tags?.GameplayTags);

                         return new FGameplayTagContainer(newTags.ToArray());
                     }
                 },
                 new AssetLoader(EExportType.LegoEmote)
                 {
                     ClassNames = ["JunoAthenaCharacterItemOverrideDefinition"],
                     LowResIconHandler = asset =>
                     {
                         var baseItemDefinition = asset.GetOrDefault<UObject?>("BaseAthenaDanceItemDefinition");
                         return baseItemDefinition?.GetObjectPath("SmallPreviewImage", "LargePreviewImage");
                     },
                     HighResIconHandler = asset =>
                     {
                         var baseItemDefinition = asset.GetOrDefault<UObject?>("BaseAthenaDanceItemDefinition");
                         return baseItemDefinition?.GetObjectPath("LargePreviewImage", "SmallPreviewImage");
                     },
                     DisplayNameHandler = asset =>
                     {
                         var baseItemDefinition = asset.GetOrDefault<UObject?>("BaseAthenaDanceItemDefinition");
                         return baseItemDefinition?.GetAnyOrDefault<FText?>("DisplayName", "ItemName")?.Text ?? asset.Name;
                     },
                     DescriptionHandler = asset =>
                     {
                         var baseItemDefinition = asset.GetOrDefault<UObject?>("BaseAthenaDanceItemDefinition");
                         return baseItemDefinition?.GetAnyOrDefault<FText?>("Description", "ItemDescription")?.Text ?? "No description.";
                     }
                 }
             ]
         },
        new (EAssetCategory.FallGuys)
        {
            Loaders = 
            [
                new AssetLoader(EExportType.FallGuysOutfit)
                {
                    ClassNames = ["AthenaCharacterItemDefinition"],
                    AllowNames = ["Bean_"],
                    PlaceholderIconPath = "FortniteGame/Content/Athena/Prototype/Textures/T_Placeholder_Item_Outfit",
                    HideRarity = true
                }
            ]
        },
        new (EAssetCategory.RocketRacing)
        {
            Loaders = 
            [
                new AssetLoader(EExportType.VehicleBody)
                {
                    ClassNames = ["FortVehicleCosmeticsItemDefinition_Body"],
                    PlaceholderIconPath = "FortniteGame/Content/Athena/Prototype/Textures/T_Placeholder_Generic",
                    HideRarity = true,
                    GameplayTagHandler = asset => GetVehicleVariantTags(asset, "SkeletalMeshInfo")
                },
                new AssetLoader(EExportType.VehicleWheel)
                {
                    ClassNames = ["FortVehicleCosmeticsItemDefinition_Wheel"],
                    PlaceholderIconPath = "FortniteGame/Content/Athena/Prototype/Textures/T_Placeholder_Generic",
                    HideRarity = true,
                    GameplayTagHandler = asset => GetVehicleVariantTags(asset, "WheelSkeletalMeshInfo")
                }
            ]
        }
    ];
    
    public void Reset()
    {
        foreach (var loader in Categories.SelectMany(category => category.Loaders))
            loader.Reset();

        AssetItem.ResetCaches();

        ActiveLoader = null;
        ActiveCollection = new ReadOnlyObservableCollection<BaseAssetItem>([]);
    }

    public async Task Load(EExportType type)
    {
        if (type is EExportType.None) return;
        
        Set(type);
        await ActiveLoader.Load();
    }

    public AssetLoader Get(EExportType type)
    {
        if (!Enum.IsDefined(type))
            type = EExportType.Outfit;
        
        return Categories.SelectMany(cat => cat.Loaders).FirstOrDefault(loader => loader.Type == type) 
               ?? throw new ArgumentOutOfRangeException(nameof(type), $"Asset type {type.Description} does not have an implemented loader.");
    }
    
    public void Set(EExportType type)
    {
        Discord.Update(type);
        ActiveLoader = Get(type);
        ActiveCollection = ActiveLoader.Filtered;
        ActiveLoader.UpdateFilterVisibility();
    }

    private static bool TryGetDatalessCoiDescriptor(UObject ams, out FStructFallback descriptor)
    {
        descriptor = null!;

        UObject? coi = null;
        if (ams.TryGetValue(out FSoftObjectPath coiPath, "CustomizableObjectInstance"))
            coi = coiPath.Load();
        else
            ams.TryGetValue(out coi, "CustomizableObjectInstance");

        return coi is not null && coi.TryGetValue(out descriptor, "Descriptor");
    }

    private static bool HasValidSkeletalMeshParameter(FStructFallback descriptor)
    {
        var skeletalMeshParams = descriptor.GetOrDefault("SkeletalMeshParameters", Array.Empty<FStructFallback>());
        return skeletalMeshParams.Any(param =>
            param.TryGetValue(out FPackageIndex meshIndex, "ParameterValue") && !meshIndex.IsNull);
    }

    private static FGameplayTagContainer? GetVehicleVariantTags(UObject asset, string meshInfoProperty)
    {
        var tags = AssetLoader.GetGameplayTags(asset);
        var tempTag = new FName("Mutable");
        if (TryGetVehicleItemDef(asset, out var itemDef) && HasDatalessVehicleMeshInfo(itemDef, meshInfoProperty))
            tempTag = new FName("Dataless");

        var newTags = new List<FGameplayTag> { new(tempTag) };
        newTags.AddRangeIfNotNull(tags?.GameplayTags);
        return new FGameplayTagContainer(newTags.ToArray());
    }

    private static bool TryGetVehicleItemDef(UObject asset, out UObject itemDef)
    {
        itemDef = null!;
        if (asset.TryGetValue(out FSoftObjectPath itemDefPath, "VehicleCosmeticsItemDef"))
        {
            itemDef = itemDefPath.Load();
            return itemDef is not null;
        }

        return asset.TryGetValue(out itemDef, "VehicleCosmeticsItemDef");
    }

    private static bool HasDatalessVehicleMeshInfo(UObject itemDef, string meshInfoProperty)
    {
        if (!itemDef.TryGetValue(out FStructFallback meshInfo, meshInfoProperty))
            return false;
        if (!meshInfo.TryGetValue(out FSoftObjectPath meshPath, "ParameterValue"))
            return false;

        return !meshPath.AssetPathName.IsNone && !string.IsNullOrWhiteSpace(meshPath.AssetPathName.Text);
    }
}
