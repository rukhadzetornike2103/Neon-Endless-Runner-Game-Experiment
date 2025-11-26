using System.Collections.Generic;
using UnityEngine;
using ObstacleType = SwingObstacle.ObstacleKind;

/// <summary>
/// Controls which Swing difficulty cycle is active and asks ObstacleSpawner
/// to build the appropriate obstacle layout.
///
/// Matches the BRANCH 2 + BRANCH 3 spec:
/// - Holds data-driven CycleDefinition objects for cycles 1–8
/// - Encodes PlayerSpeed, GravityStrength, ObstacleDensity, and ObstacleMix
/// - Exposes ApplyCycle(int) for higher-level systems (e.g. Swing_CycleBootstrap)
/// </summary>
[DisallowMultipleComponent]
public class CycleManager : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] SwingController controller;
    [SerializeField] RopePhysics ropePhysics;
    [SerializeField] ObstacleSpawner spawner;

    [Header("Cycle State")]
    [SerializeField] int currentCycle = 1;
    public int CurrentCycle => currentCycle;

    // Internal cycle definitions 1–8, built from the spec.
    readonly List<CycleDefinition> cycleDefinitions = new();
    bool initialized;

    void Awake()
    {
        BuildDefinitionsIfNeeded();
    }

    void Start()
    {
        if (controller == null || spawner == null)
        {
            Debug.LogError("[CycleManager] Missing refs (controller or spawner).");
            enabled = false;
            return;
        }

        ApplyCycle(currentCycle);
    }

    void BuildDefinitionsIfNeeded()
    {
        if (initialized) return;

        cycleDefinitions.Clear();

        // ----- Cycle 1: Spatial Foundations -----
        {
            var def = new CycleDefinition
            {
                CycleNumber = 1,
                PlayerSpeed = 2.5f,
                GravityStrength = 10.0f,
                ObstacleDensity = 0.2f, // 1 per 5 anchors
                ObstacleMix = new List<ObstacleSpawnConfig>(),
                ObstacleParameters = new Dictionary<string, float>()
            };

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.MirrorWall,
                SpawnWeight = 0.3f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "delay", 2.0f }
                }
            });

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.BasicGate,
                SpawnWeight = 0.7f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "width", 3.0f }
                }
            });

            cycleDefinitions.Add(def);
        }

        // ----- Cycle 2: Temporal Introduction -----
        {
            var def = new CycleDefinition
            {
                CycleNumber = 2,
                PlayerSpeed = 2.8f,      // +12%
                GravityStrength = 11.0f,
                ObstacleDensity = 0.25f, // 1 per 4 anchors
                ObstacleMix = new List<ObstacleSpawnConfig>(),
                ObstacleParameters = new Dictionary<string, float>()
            };

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.TimeGate,
                SpawnWeight = 0.4f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "cycleTime", 3.0f },
                    { "openRatio", 0.5f }
                }
            });

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.EchoPlayer,
                SpawnWeight = 0.3f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "delay", 1.5f },
                    { "recordTime", 5.0f }
                }
            });

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.MirrorWall,
                SpawnWeight = 0.3f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "delay", 1.8f } // 10% faster than Cycle 1
                }
            });

            cycleDefinitions.Add(def);
        }

        // ----- Cycle 3: Gravity Manipulation -----
        {
            var def = new CycleDefinition
            {
                CycleNumber = 3,
                PlayerSpeed = 3.1f,       // +11%
                GravityStrength = 12.0f,
                ObstacleDensity = 0.285f, // 1 per 3.5 anchors
                ObstacleMix = new List<ObstacleSpawnConfig>(),
                ObstacleParameters = new Dictionary<string, float>()
            };

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.GravityWell,
                SpawnWeight = 0.35f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "strength", 3.0f },
                    { "radius", 2.0f }
                }
            });

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.AntiGravity,
                SpawnWeight = 0.25f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "strength", 2.5f },
                    { "radius", 1.8f }
                }
            });

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.TimeGate,
                SpawnWeight = 0.25f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "cycleTime", 2.7f },
                    { "openRatio", 0.5f }
                }
            });

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.EchoPlayer,
                SpawnWeight = 0.15f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "delay", 1.3f },
                    { "recordTime", 4.5f }
                }
            });

            cycleDefinitions.Add(def);
        }

        // ----- Cycle 4: Quantum States -----
        {
            var def = new CycleDefinition
            {
                CycleNumber = 4,
                PlayerSpeed = 3.4f,       // +10%
                GravityStrength = 13.0f,
                ObstacleDensity = 0.333f, // 1 per 3 anchors
                ObstacleMix = new List<ObstacleSpawnConfig>(),
                ObstacleParameters = new Dictionary<string, float>()
            };

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.SuperpositionWall,
                SpawnWeight = 0.3f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "solidTime", 2.0f },
                    { "passableTime", 1.5f }
                }
            });

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.QuantumTunnel,
                SpawnWeight = 0.25f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    // Angles encoded as degrees in four entries.
                    { "angle0", 45f },
                    { "angle1", 135f },
                    { "angle2", 225f },
                    { "angle3", 315f }
                }
            });

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.GravityWell,
                SpawnWeight = 0.25f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "strength", 4.5f },
                    { "radius", 2.5f }
                }
            });

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.AntiGravity,
                SpawnWeight = 0.2f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "strength", 3.5f },
                    { "radius", 2.2f }
                }
            });

            cycleDefinitions.Add(def);
        }

        // ----- Cycle 5: Perspective Shifts -----
        {
            var def = new CycleDefinition
            {
                CycleNumber = 5,
                PlayerSpeed = 3.7f,
                GravityStrength = 14.0f,
                ObstacleDensity = 0.36f,
                ObstacleMix = new List<ObstacleSpawnConfig>(),
                ObstacleParameters = new Dictionary<string, float>()
            };

            // Perspective Shifters (30%)
            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.PerspectiveShifter,
                SpawnWeight = 0.30f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "angleDegrees", 90f },
                    { "duration", 2.0f }
                }
            });

            // Dimension Folders (25%)
            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.DimensionFolder,
                SpawnWeight = 0.25f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "foldRadius", 3.0f },
                    { "foldFactor", 1.5f },
                    { "activeDuration", 3.0f }
                }
            });

            // Superposition (20%)
            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.SuperpositionWall,
                SpawnWeight = 0.20f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "solidTime", 1.8f },
                    { "passableTime", 1.3f }
                }
            });

            // Quantum Tunnels (15%)
            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.QuantumTunnel,
                SpawnWeight = 0.15f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "angle0", 45f },
                    { "angle1", 135f },
                    { "angle2", 225f },
                    { "angle3", 315f }
                }
            });

            // Gravity Wells (10%)
            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.GravityWell,
                SpawnWeight = 0.10f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "strength", 5.0f },
                    { "radius", 2.7f }
                }
            });

            cycleDefinitions.Add(def);
        }

        // ----- Cycle 6: Predictive Challenges -----
        {
            var def = new CycleDefinition
            {
                CycleNumber = 6,
                PlayerSpeed = 4.0f,
                GravityStrength = 15.0f,
                ObstacleDensity = 0.38f,
                ObstacleMix = new List<ObstacleSpawnConfig>(),
                ObstacleParameters = new Dictionary<string, float>()
            };

            // Mind Readers (35%)
            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.MindReader,
                SpawnWeight = 0.35f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "horizon", 1.2f },
                    { "blockRadius", 1.5f },
                    { "baseAccuracy", 0.6f },
                    { "maxAccuracy", 0.85f }
                }
            });

            // Emotion Reactors (25%)
            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.EmotionReactor,
                SpawnWeight = 0.25f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "window", 4.0f },
                    { "calmFreq", 0.7f },
                    { "aggFreq", 1.4f }
                }
            });

            // Perspective Shifters (20%)
            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.PerspectiveShifter,
                SpawnWeight = 0.20f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "angleDegrees", 90f },
                    { "duration", 2.2f }
                }
            });

            // Dimension Folders (15%)
            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.DimensionFolder,
                SpawnWeight = 0.15f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "foldRadius", 3.2f },
                    { "foldFactor", 1.7f },
                    { "activeDuration", 3.2f }
                }
            });

            // Superposition (5%)
            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.SuperpositionWall,
                SpawnWeight = 0.05f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "solidTime", 1.6f },
                    { "passableTime", 1.2f }
                }
            });

            cycleDefinitions.Add(def);
        }

        // ----- Cycle 7: Cosmic Integration -----
        {
            var def = new CycleDefinition
            {
                CycleNumber = 7,
                PlayerSpeed = 4.2f,
                GravityStrength = 16.0f,
                ObstacleDensity = 0.40f,
                ObstacleMix = new List<ObstacleSpawnConfig>(),
                ObstacleParameters = new Dictionary<string, float>()
            };

            // Living Obstacles (40%)
            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.LivingObstacle,
                SpawnWeight = 0.40f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "coordinationRadius", 5.0f },
                    { "baseDelay", 0.4f },
                    { "randomOffset", 0.3f }
                }
            });

            // Mind Readers (15%)
            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.MindReader,
                SpawnWeight = 0.15f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "horizon", 1.3f },
                    { "blockRadius", 1.6f },
                    { "baseAccuracy", 0.65f },
                    { "maxAccuracy", 0.88f }
                }
            });

            // Emotion Reactors (15%)
            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.EmotionReactor,
                SpawnWeight = 0.15f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "window", 4.2f },
                    { "calmFreq", 0.65f },
                    { "aggFreq", 1.45f }
                }
            });

            // Environmental Memory is treated as a global system parameter.
            def.ObstacleParameters["environmentMemoryWeight"] = 0.30f;

            cycleDefinitions.Add(def);
        }

        // ----- Cycle 8: Transcendence (Full Mix) -----
        {
            var def = new CycleDefinition
            {
                CycleNumber = 8,
                PlayerSpeed = 4.3f,
                GravityStrength = 16.0f,
                ObstacleDensity = 0.42f,
                ObstacleMix = new List<ObstacleSpawnConfig>(),
                ObstacleParameters = new Dictionary<string, float>()
            };

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.LivingObstacle,
                SpawnWeight = 0.25f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "coordinationRadius", 5.5f },
                    { "baseDelay", 0.35f },
                    { "randomOffset", 0.35f }
                }
            });

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.MindReader,
                SpawnWeight = 0.20f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "horizon", 1.4f },
                    { "blockRadius", 1.7f },
                    { "baseAccuracy", 0.7f },
                    { "maxAccuracy", 0.9f }
                }
            });

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.EmotionReactor,
                SpawnWeight = 0.15f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "window", 4.5f },
                    { "calmFreq", 0.6f },
                    { "aggFreq", 1.5f }
                }
            });

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.PerspectiveShifter,
                SpawnWeight = 0.15f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "angleDegrees", 90f },
                    { "duration", 2.4f }
                }
            });

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.DimensionFolder,
                SpawnWeight = 0.10f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "foldRadius", 3.5f },
                    { "foldFactor", 1.8f },
                    { "activeDuration", 3.5f }
                }
            });

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.SuperpositionWall,
                SpawnWeight = 0.05f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "solidTime", 1.4f },
                    { "passableTime", 1.1f }
                }
            });

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.QuantumTunnel,
                SpawnWeight = 0.05f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "angle0", 45f },
                    { "angle1", 135f },
                    { "angle2", 225f },
                    { "angle3", 315f }
                }
            });

            def.ObstacleMix.Add(new ObstacleSpawnConfig
            {
                Type = ObstacleType.GravityWell,
                SpawnWeight = 0.05f,
                TypeSpecificParams = new Dictionary<string, float>
                {
                    { "strength", 5.5f },
                    { "radius", 2.9f }
                }
            });

            def.ObstacleParameters["cosmicEventChance"] = 0.25f;

            cycleDefinitions.Add(def);
        }

        initialized = true;
    }

    CycleDefinition GetDefinition(int cycleIndex)
    {
        BuildDefinitionsIfNeeded();

        // Clamp to known range (1–8 for now).
        if (cycleIndex < 1) cycleIndex = 1;
        if (cycleIndex > cycleDefinitions.Count) cycleIndex = cycleDefinitions.Count;

        return cycleDefinitions[cycleIndex - 1];
    }

    /// <summary>
    /// Apply parameters + layout for a given cycle index.
    /// Higher-level systems (Bootstrap, RunMeta, etc.) call this.
    /// </summary>
    public void ApplyCycle(int cycleIndex)
    {
        var def = GetDefinition(cycleIndex);
        currentCycle = def.CycleNumber;

        ApplyPlayerParameters(def);
        ApplyObstacleLayout(def);
    }

    /// <summary>
    /// Hook to apply PlayerSpeed + GravityStrength to the swing systems.
    /// </summary>
    void ApplyPlayerParameters(CycleDefinition def)
    {
        float clampedSpeed = Mathf.Clamp(def.PlayerSpeed, 1f, 10f);
        float clampedGravity = Mathf.Clamp(def.GravityStrength, 5f, 30f);

        bool appliedThroughController = false;

        if (controller != null)
        {
            controller.ApplyCycleParameters(clampedSpeed, clampedGravity);
            appliedThroughController = true;
        }
        else
        {
            Debug.LogWarning("[CycleManager] SwingController not assigned; cycle player parameters not applied to movement.");
        }

        // Fallback: at least push gravity directly if controller is missing.
        if (!appliedThroughController)
        {
            if (ropePhysics != null)
            {
                ropePhysics.SetGravity(clampedGravity);
            }
            else
            {
                Debug.LogWarning("[CycleManager] RopePhysics not assigned; gravity override was skipped.");
            }
        }
    }

    /// <summary>
    /// Delegate the obstacle layout to ObstacleSpawner using the CycleDefinition.
    /// Uses cycle-specific spawn helpers, but all weights come from the data model.
    /// </summary>
    void ApplyObstacleLayout(CycleDefinition def)
    {
        switch (def.CycleNumber)
        {
            case 1:
            {
                float mirrorChance = def.GetWeight(ObstacleType.MirrorWall);
                spawner.SpawnCycle1Layout(
                    count: 10,
                    firstX: 6f,
                    spacing: 6f,
                    y: 0f,
                    mirrorChance: mirrorChance
                );
                break;
            }

            case 2:
            {
                float timeGateChance = def.GetWeight(ObstacleType.TimeGate);
                float echoChance = def.GetWeight(ObstacleType.EchoPlayer);
                float mirrorChance = def.GetWeight(ObstacleType.MirrorWall);

                spawner.SpawnCycle2Layout(
                    count: 12,
                    firstX: 6f,
                    spacing: 5.5f,
                    y: 0f,
                    timeGateChance: timeGateChance,
                    echoChance: echoChance,
                    mirrorChance: mirrorChance
                );
                break;
            }

            case 3:
            {
                float gravityWellChance = def.GetWeight(ObstacleType.GravityWell);
                float antiGravityChance = def.GetWeight(ObstacleType.AntiGravity);
                float timeGateChance = def.GetWeight(ObstacleType.TimeGate);
                float echoChance = def.GetWeight(ObstacleType.EchoPlayer);

                spawner.SpawnCycle3Layout(
                    count: 14,
                    firstX: 6f,
                    spacing: 5.0f,
                    y: 0f,
                    gravityWellChance: gravityWellChance,
                    antiGravityChance: antiGravityChance,
                    timeGateChance: timeGateChance,
                    echoChance: echoChance
                );
                break;
            }

            case 4:
            {
                float superpositionChance = def.GetWeight(ObstacleType.SuperpositionWall);
                float quantumChance = def.GetWeight(ObstacleType.QuantumTunnel);
                float gravityWellChance = def.GetWeight(ObstacleType.GravityWell);
                float antiGravityChance = def.GetWeight(ObstacleType.AntiGravity);

                spawner.SpawnCycle4Layout(
                    count: 16,
                    firstX: 6f,
                    spacing: 4.7f,
                    y: 0f,
                    superpositionChance: superpositionChance,
                    quantumChance: quantumChance,
                    gravityWellChance: gravityWellChance,
                    antiGravityChance: antiGravityChance
                );
                break;
            }

            case 5:
            {
                float perspectiveChance = def.GetWeight(ObstacleType.PerspectiveShifter);
                float dimensionChance = def.GetWeight(ObstacleType.DimensionFolder);
                float superpositionChance = def.GetWeight(ObstacleType.SuperpositionWall);
                float quantumChance = def.GetWeight(ObstacleType.QuantumTunnel);
                float gravityWellChance = def.GetWeight(ObstacleType.GravityWell);

                spawner.SpawnCycle5Layout(
                    count: 18,
                    firstX: 6f,
                    spacing: 4.4f,
                    y: 0f,
                    perspectiveChance: perspectiveChance,
                    dimensionChance: dimensionChance,
                    superpositionChance: superpositionChance,
                    quantumChance: quantumChance,
                    gravityWellChance: gravityWellChance
                );
                break;
            }

            case 6:
            {
                float mindReaderChance = def.GetWeight(ObstacleType.MindReader);
                float emotionReactorChance = def.GetWeight(ObstacleType.EmotionReactor);
                float perspectiveChance = def.GetWeight(ObstacleType.PerspectiveShifter);
                float dimensionChance = def.GetWeight(ObstacleType.DimensionFolder);
                float superpositionChance = def.GetWeight(ObstacleType.SuperpositionWall);

                spawner.SpawnCycle6Layout(
                    count: 20,
                    firstX: 6f,
                    spacing: 4.2f,
                    y: 0f,
                    mindReaderChance: mindReaderChance,
                    emotionReactorChance: emotionReactorChance,
                    perspectiveChance: perspectiveChance,
                    dimensionChance: dimensionChance,
                    superpositionChance: superpositionChance
                );
                break;
            }

            case 7:
            {
                float livingChance = def.GetWeight(ObstacleType.LivingObstacle);
                float mindReaderChance = def.GetWeight(ObstacleType.MindReader);
                float emotionReactorChance = def.GetWeight(ObstacleType.EmotionReactor);

                spawner.SpawnCycle7Layout(
                    count: 22,
                    firstX: 6f,
                    spacing: 4.0f,
                    y: 0f,
                    livingChance: livingChance,
                    mindReaderChance: mindReaderChance,
                    emotionReactorChance: emotionReactorChance
                );
                break;
            }

            case 8:
            default:
            {
                float livingChance = def.GetWeight(ObstacleType.LivingObstacle);
                float mindReaderChance = def.GetWeight(ObstacleType.MindReader);
                float emotionReactorChance = def.GetWeight(ObstacleType.EmotionReactor);
                float perspectiveChance = def.GetWeight(ObstacleType.PerspectiveShifter);
                float dimensionChance = def.GetWeight(ObstacleType.DimensionFolder);
                float superpositionChance = def.GetWeight(ObstacleType.SuperpositionWall);
                float quantumChance = def.GetWeight(ObstacleType.QuantumTunnel);
                float gravityWellChance = def.GetWeight(ObstacleType.GravityWell);

                spawner.SpawnCycle8Layout(
                    count: 24,
                    firstX: 6f,
                    spacing: 3.8f,
                    y: 0f,
                    livingChance: livingChance,
                    mindReaderChance: mindReaderChance,
                    emotionReactorChance: emotionReactorChance,
                    perspectiveChance: perspectiveChance,
                    dimensionChance: dimensionChance,
                    superpositionChance: superpositionChance,
                    quantumChance: quantumChance,
                    gravityWellChance: gravityWellChance
                );
                break;
            }
        }
    }

    // ---------- DATA STRUCTURES (from spec) ----------

    [System.Serializable]
    public class CycleDefinition
    {
        public int CycleNumber;
        public float PlayerSpeed;     // units/sec
        public float GravityStrength; // m/s²
        public float ObstacleDensity; // obstacles per anchor

        public List<ObstacleSpawnConfig> ObstacleMix;
        public Dictionary<string, float> ObstacleParameters;

        public float GetWeight(ObstacleType type)
        {
            if (ObstacleMix == null) return 0f;

            for (int i = 0; i < ObstacleMix.Count; i++)
            {
                if (ObstacleMix[i].Type == type)
                    return ObstacleMix[i].SpawnWeight;
            }

            return 0f;
        }

        public Dictionary<string, float> GetTypeParams(ObstacleType type)
        {
            if (ObstacleMix == null) return null;

            for (int i = 0; i < ObstacleMix.Count; i++)
            {
                if (ObstacleMix[i].Type == type)
                    return ObstacleMix[i].TypeSpecificParams;
            }

            return null;
        }
    }

    [System.Serializable]
    public class ObstacleSpawnConfig
    {
        public ObstacleType Type;
        public float SpawnWeight; // Relative probability
        public Dictionary<string, float> TypeSpecificParams;
    }
}
