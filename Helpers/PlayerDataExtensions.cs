using System.Linq;

namespace DebugMod.Helpers
{
    public static class PlayerDataExtensions
    {
        #region Maps
        private static readonly string[] baseMaps = [
            nameof(PlayerData.HasAbyssMap),
            nameof(PlayerData.HasAqueductMap),
            nameof(PlayerData.HasArboriumMap),
            nameof(PlayerData.HasBellhartMap),
            nameof(PlayerData.HasBoneforestMap),
            nameof(PlayerData.HasCitadelUnderstoreMap),
            nameof(PlayerData.HasCloverMap),
            nameof(PlayerData.HasCogMap),
            nameof(PlayerData.HasCoralMap),
            nameof(PlayerData.HasCradleMap),
            nameof(PlayerData.HasCrawlMap),
            nameof(PlayerData.HasDocksMap),
            nameof(PlayerData.HasDustpensMap),
            nameof(PlayerData.HasGreymoorMap),
            nameof(PlayerData.HasHallsMap),
            nameof(PlayerData.HasHangMap),
            nameof(PlayerData.HasHuntersNestMap),
            nameof(PlayerData.HasJudgeStepsMap),
            nameof(PlayerData.HasLibraryMap),
            nameof(PlayerData.HasMossGrottoMap),
            nameof(PlayerData.HasPeakMap),
            nameof(PlayerData.HasShellwoodMap),
            nameof(PlayerData.HasSlabMap),
            nameof(PlayerData.HasSongGateMap),
            nameof(PlayerData.HasSwampMap),
            nameof(PlayerData.HasWardMap),
            nameof(PlayerData.HasWeavehomeMap),
        ];

        private static readonly string[] seaMaps = [
            nameof(PlayerData.HasBayTownMap),
            nameof(PlayerData.HasBaySeaMap),
            nameof(PlayerData.HasBayFortMap),
            nameof(PlayerData.HasBlueIslandMap),
            // nameof(PlayerData.HasBayGalleonMap), // Excluded by MapBoolList, needs manual verification
            nameof(PlayerData.HasBayKelpForestMap),
        ];

        private static readonly string[] maps = VersionHelper.SeaOfSorrow ? [..baseMaps, ..seaMaps] : baseMaps;

        extension(PlayerData pd)
        {
            public bool DebugModAllMaps
            {
                get => maps.All(pd.GetBool);
                set
                {
                    foreach (string m in maps) PlayerData.instance.SetBool(m, value);
                }
            } 
        }
        #endregion
        
        #region Travel
        private static readonly string[] baseBellways = [
            nameof(PlayerData.UnlockedAqueductStation),
            nameof(PlayerData.UnlockedBelltownStation),
            nameof(PlayerData.UnlockedBoneforestEastStation),
            nameof(PlayerData.UnlockedCityStation),
            nameof(PlayerData.UnlockedCoralTowerStation),
            nameof(PlayerData.UnlockedDocksStation),
            nameof(PlayerData.UnlockedGreymoorStation),
            nameof(PlayerData.UnlockedPeakStation),
            nameof(PlayerData.UnlockedShadowStation),
            nameof(PlayerData.UnlockedShellwoodStation),
        ];

        private static readonly string[] baseVentricas = [
            nameof(PlayerData.UnlockedArboriumTube),
            nameof(PlayerData.UnlockedCityBellwayTube),
            nameof(PlayerData.UnlockedEnclaveTube),
            nameof(PlayerData.UnlockedHangTube),
            nameof(PlayerData.UnlockedSongTube),
            nameof(PlayerData.UnlockedUnderTube),
        ];

        private static readonly string[] seaLocations = [
            nameof(PlayerData.DiscoveredLocation_Reef),
            nameof(PlayerData.DiscoveredLocation_Blue),
            nameof(PlayerData.DiscoveredLocation_Raft),
            nameof(PlayerData.DiscoveredLocation_Fort),
            nameof(PlayerData.DiscoveredLocation_Mansion),
            nameof(PlayerData.DiscoveredLocation_DeepCave),
            nameof(PlayerData.DiscoveredLocation_Pillars),
            nameof(PlayerData.DiscoveredLocation_Armada),
        ];
        
        private static readonly string[] fastTravel = VersionHelper.SeaOfSorrow ? [..baseBellways, ..baseVentricas, ..seaLocations, nameof(PlayerData.instance.UnlockedBaySubmersible)] 
            : [..baseBellways, ..baseVentricas];

        private static readonly string[] bellways = [.. baseBellways];
        private static readonly string[] ventricas = [.. baseVentricas];
  
        extension(PlayerData pd)
        {
            public bool DebugModAllBellways
            {
                get => bellways.All(pd.GetBool);
                set
                {
                    foreach (string f in bellways) PlayerData.instance.SetBool(f, value);
                }
            }

            public bool DebugModAllVentricas
            {
                get => ventricas.All(pd.GetBool);
                set
                {
                    foreach (string f in ventricas) PlayerData.instance.SetBool(f, value);
                }
            }
            
            /// <summary>
            /// Requires Sea of Sorrow
            /// </summary>
            public bool DebugModAllIslands
            {
                get => seaLocations.All(pd.GetBool);
                set
                {
                    foreach (string f in seaLocations) PlayerData.instance.SetBool(f, value);
                }
            }
            
            public bool DebugModAllFastTravel
            {
                get => fastTravel.All(pd.GetBool);
                set
                {
                    pd.DebugModAllBellways = value;
                    pd.DebugModAllVentricas = value;
                    if (VersionHelper.SeaOfSorrow)
                    {
                        pd.DebugModAllIslands = value;
                        PlayerData.instance.UnlockedBaySubmersible = value;
                    }
                }
            }
        }

        #endregion
        
    }
}