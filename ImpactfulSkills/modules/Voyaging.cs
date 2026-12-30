using HarmonyLib;
using ImpactfulSkills.common;
using Jotunn.Configs;
using Jotunn.Managers;
using System.Collections.Generic;
using System.Reflection.Emit;
using UnityEngine;
using UnityEngine.UI;

namespace ImpactfulSkills.patches
{
    public static class Voyaging
    {
        public static Skills.SkillType VoyagingSkill = 0;
        public static void SetupSailingSkill()
        {
            SkillConfig voyage = new SkillConfig();
            voyage.Name = "$skill_Voyager";
            voyage.Description = "$skill_Voyager_description";
            voyage.Icon = ImpactfulSkills.EmbeddedResourceBundle.LoadAsset<Sprite>("Assets/Custom/Icons/skill_icons/voyager.png");
            voyage.Identifier = "midnightsfx.voyager";
            voyage.IncreaseStep = 0.15f;
            VoyagingSkill = SkillManager.Instance.AddSkill(voyage);
            ConsoleSkillNames.Register(voyage);
        }

        /// <summary>
        /// The Voyager factor of the best sailor aboard, which is what the ship sails with, and the sum of everyone
        /// else's. Ship physics and damage run on whichever player's computer owns the ship, not always the best sailor's.
        /// </summary>
        private static float BestSailor(Ship ship, out float restOfCrew) {
            float best = 0f;
            float total = 0f;
            foreach (Player player in ship.m_players) {
                if (player == null) { continue; }
                float factor = SkillCaps.BonusFactor(player.GetSyncedSkillFactor(VoyagingSkill), ValConfig.VoyagerBonusesPastLevel100);
                best = Mathf.Max(best, factor);
                total += factor;
            }
            restOfCrew = total - best;
            return best;
        }

        // For level requirements, rounded back to a whole level since 0.35f * 100 is just under 35.
        private static float BestSailorLevel(Ship ship) => Mathf.Round(BestSailor(ship, out _) * 100f);

        [HarmonyPatch(typeof(Ship), nameof(Ship.GetSailForce))]
        public static class VoyagerSpeedPatch
        {
            // Vanilla applies the returned force up at the mast, where a bigger one tips small ships over. The bonus is
            // applied at the centre of mass instead, which adds the same speed and no tilt.
            private static void Postfix(Ship __instance, Vector3 __result) {
                if (ValConfig.EnableVoyager.Value != true) { return; }

                float multiplier = 1f + BestSailor(__instance, out float restOfCrew) * ValConfig.VoyagerSailingSpeedFactor.Value;
                if (ValConfig.EnableFriendsRowSpeedBonus.Value) {
                    multiplier *= 1f + restOfCrew * ValConfig.MaxFriendsRowSpeedBonus.Value;
                }
                __instance.m_body.AddForce(__result * ((multiplier - 1f) * __instance.m_body.mass), ForceMode.Impulse);
            }
        }

        // UpdateSail runs on every client, not only the ship's owner, so passengers gain XP too. Measured by position,
        // since the ship's rigidbody has no velocity on the other clients.
        [HarmonyPatch(typeof(Ship))]
        public static class VoyagerXPPatch {
            static Vector3 lastPosition = Vector3.zero;
            static float lastTimer = 0f;

            [HarmonyPatch("UpdateSail")]
            private static void Postfix(Ship __instance) {
                if (ValConfig.EnableVoyager.Value == false || Player.m_localPlayer == null) { return; }
                // Only the boat the LOCAL player is actually aboard (driver or passenger).
                if (!__instance.IsPlayerInBoat(Player.m_localPlayer)) { return; }

                if (lastPosition == Vector3.zero || lastTimer == 0) {
                    lastPosition = __instance.transform.position;
                    lastTimer = Time.realtimeSinceStartup;
                }
                if (Time.realtimeSinceStartup > lastTimer + ValConfig.VoyagerSkillXPCheckFrequency.Value) {
                    lastTimer = Time.realtimeSinceStartup;
                    float distance = Vector3.Distance(lastPosition, __instance.transform.position);
                    // Threshold avoids idle bob/drift granting XP on an anchored boat.
                    if (distance > 2f) {
                        Player.m_localPlayer.RaiseSkill(VoyagingSkill, ValConfig.VoyagerSkillGainRate.Value);
                        lastPosition = __instance.transform.position;
                    }
                }
            }
        }

        [HarmonyPatch(typeof(WearNTear), nameof(WearNTear.RPC_Damage))]
        public static class ShipDamageReduction {
            private static void Prefix(WearNTear __instance, HitData hit) {
                if (__instance.m_materialType != WearNTear.MaterialType.Wood || !ValConfig.EnableVoyager.Value || !ValConfig.EnableBoatDamageReduction.Value) { return; }
                Ship ship = __instance.GetComponent<Ship>();
                if (ship == null || BestSailorLevel(ship) < ValConfig.BoatDamageReductionLevel.Value) { return; }

                // Stops at 100% even past level 100, so damage never repairs the ship.
                float dmg_reduction = Mathf.Clamp01(BestSailor(ship, out _) * ValConfig.VoyagerDamageReductionAmount.Value);
                Logger.LogDebug($"Reducing Ship damage by {dmg_reduction * 100}%");
                hit.m_damage.Modify(1 - dmg_reduction);
            }
        }

        // Stops a ship damaging itself when it rams something, while someone aboard has the skill. Decided per
        // collision where ImpactEffect.OnCollisionEnter reads m_damageToSelf, since carts, battering rams, catapults and
        // falling ice stalactites set that flag too.
        [HarmonyPatch(typeof(ImpactEffect))]
        public static class ShipDamageImpactReduction {
            [HarmonyTranspiler]
            [HarmonyPatch(nameof(ImpactEffect.OnCollisionEnter))]
            static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
                var codeMatcher = new CodeMatcher(instructions);
                if (codeMatcher.TryMatchStartForward("Unable to patch Voyager impact resistance.",
                    new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ImpactEffect), nameof(ImpactEffect.m_damageToSelf)))
                )) {
                    codeMatcher.Advance(1).InsertAndAdvance(
                        new CodeInstruction(OpCodes.Ldarg_0),
                        Transpilers.EmitDelegate(ImpactDamagesSelf)
                    );
                }
                return codeMatcher.Instructions();
            }

            public static bool ImpactDamagesSelf(bool damageToSelf, ImpactEffect impact) {
                if (!damageToSelf || !ValConfig.EnableVoyager.Value || !ValConfig.VoyagerImpactResistance.Value) { return damageToSelf; }
                Ship ship = impact.GetComponent<Ship>();
                return ship == null || ship.m_players.Count == 0 || BestSailorLevel(ship) < ValConfig.VoyagerImpactResistanceLevel.Value;
            }
        }

        [HarmonyPatch(typeof(Ship))]
        public static class PaddlingIsFasterPatch
        {
            [HarmonyTranspiler]
            [HarmonyPatch(nameof(Ship.CustomFixedUpdate))]
            static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var codeMatcher = new CodeMatcher(instructions);
                if (codeMatcher.TryMatchStartForward("Unable to patch paddle speed improvement.",
                    new CodeMatch(OpCodes.Ldarg_0),
                    new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Ship), nameof(Ship.m_body))),
                    new CodeMatch(OpCodes.Ldloc_S),
                    new CodeMatch(OpCodes.Ldarg_0),
                    new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Ship), nameof(Ship.m_body))),
                    new CodeMatch(OpCodes.Callvirt),
                    new CodeMatch(OpCodes.Ldarg_1)
                )) {
                    codeMatcher.Advance(3).InsertAndAdvance(
                        new CodeInstruction(OpCodes.Ldarg_0),
                        Transpilers.EmitDelegate(PaddleSpeedImprovement)
                    );
                }
                return codeMatcher.Instructions();
            }

            public static Vector3 PaddleSpeedImprovement(Vector3 ship_motion, Ship ship) {
                if (ValConfig.EnableVoyager.Value == false || BestSailorLevel(ship) < ValConfig.VoyagerPaddleSpeedBonusLevel.Value) { return ship_motion; }
                return ship_motion * (1f + ValConfig.VoyagerPaddleSpeedBonus.Value * BestSailor(ship, out _));
            }
        }

        // Ship.GetWindAngleFactor gives the sail no wind once it blows within acos(0.8) (~37 degrees) of the bow, ramping back
        // to full by acos(0.75) (~41 degrees). Voyager narrows that dead zone from VoyagerReduceCuttingStart up to level 100.
        private const float VanillaFullWindHeadwind = 0.75f;
        private const float VanillaNoWindHeadwind = 0.8f;
        private static readonly float VanillaCuttingAngle = Mathf.Acos(VanillaFullWindHeadwind) * Mathf.Rad2Deg;

        // 0 at VoyagerReduceCuttingStart, 1 at level 100.
        private static float GetCuttingProgress(float skillLevel) {
            return Mathf.InverseLerp(ValConfig.VoyagerReduceCuttingStart.Value, 100f, skillLevel);
        }

        // The closest the wind can get to the bow (in degrees) while the sail still catches all of it.
        private static float GetCuttingAngle(float cuttingProgress) {
            return Mathf.Lerp(VanillaCuttingAngle, ValConfig.VoyagerCuttingMinAngle.Value, cuttingProgress);
        }

        // Ship.GetWindAngleFactor with its dead zone narrowed to GetCuttingAngle, and the penalty for every other wind angle
        // shrinking over the same levels. headwind is 1 with the wind dead ahead and -1 with it straight behind.
        private static float SkilledWindAngleFactor(float headwind, float cuttingProgress) {
            float angleFactor = Mathf.Min(1f, Mathf.Lerp(0.7f, 1f, 1f - Mathf.Abs(headwind)) + cuttingProgress);
            float cuttingAngle = GetCuttingAngle(cuttingProgress);
            if (cuttingAngle <= 0f) { return angleFactor; }

            // Stretch the wind's angle off the bow so the vanilla dead-zone ramp ends at the narrowed cutting angle.
            float windAngle = Mathf.Acos(Mathf.Clamp(headwind, -1f, 1f)) * Mathf.Rad2Deg;
            float stretchedHeadwind = Mathf.Cos(Mathf.Min(windAngle * VanillaCuttingAngle / cuttingAngle, 180f) * Mathf.Deg2Rad);
            return angleFactor * (1f - Mathf.InverseLerp(VanillaFullWindHeadwind, VanillaNoWindHeadwind, stretchedHeadwind));
        }

        [HarmonyPatch(typeof(Ship), nameof(Ship.GetWindAngleFactor))]
        public static class VoyagerAnglePatch
        {
            private static void Postfix(Ship __instance, ref float __result)
            {
                if (ValConfig.EnableVoyager.Value != true) { return; }

                float cuttingProgress = GetCuttingProgress(BestSailorLevel(__instance));
                if (cuttingProgress <= 0f) { return; }

                float headwind = Vector3.Dot(EnvMan.instance.GetWindDir(), -__instance.transform.forward);
                __result = SkilledWindAngleFactor(headwind, cuttingProgress);
            }
        }

        // Shades in the part of the ship HUD's dark headwind arc that Voyager has made sailable, so the arc visibly
        // shrinks toward the bow as the skill grows.
        [HarmonyPatch(typeof(Hud), nameof(Hud.UpdateShipHud))]
        public static class VoyagerCuttingHudPatch {
            // The wind ring's sprite (ship_circle_bw) paints its dark arc out to ~44 degrees either side of the bow, a
            // little past the vanilla cutting angle, so the shading runs out to meet the lit part of the ring.
            const float RingDarkArcAngle = 44f;
            // Inner and outer edge of the ring's band as a fraction of the sprite's half-width, measured from ship_circle_bw.
            const float RingInnerRadius = 0.912f;
            const float RingOuterRadius = 0.988f;
            // The ring art is about this bright just outside the dark arc; applied to the ring's tint so the shading matches.
            const float RingLitBrightness = 0.7f;

            static Sprite ringSprite;
            static Image starboardShade;
            static Image portShade;
            static Hud failedHud;

            private static void Postfix(Hud __instance, Player player) {
                float cuttingProgress = 0f;
                Ship ship = player != null ? player.GetControlledShip() : null;
                if (ValConfig.EnableVoyager.Value && ship != null) {
                    cuttingProgress = GetCuttingProgress(BestSailorLevel(ship));
                }
                if (cuttingProgress <= 0f) {
                    // Unity-overloaded null check is false once the Hud is destroyed (e.g. logout).
                    if (starboardShade != null) { starboardShade.enabled = false; }
                    if (portShade != null) { portShade.enabled = false; }
                    return;
                }
                if (starboardShade == null && (failedHud == __instance || !TryCreateShades(__instance))) { return; }

                // Each radial fill starts at the bow and sweeps outward; rotating it by the cutting angle starts it at the
                // edge of the remaining dead zone instead.
                float cuttingAngle = GetCuttingAngle(cuttingProgress);
                float fill = (RingDarkArcAngle - cuttingAngle) / 360f;
                starboardShade.fillAmount = fill;
                starboardShade.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -cuttingAngle);
                starboardShade.enabled = true;
                portShade.fillAmount = fill;
                portShade.rectTransform.localRotation = Quaternion.Euler(0f, 0f, cuttingAngle);
                portShade.enabled = true;
            }

            private static bool TryCreateShades(Hud hud) {
                Transform circle = hud.m_shipWindIndicatorRoot.Find("Circle");
                Image circleImage = circle != null ? circle.GetComponent<Image>() : null;
                if (circleImage == null) {
                    Logger.LogWarning("Voyager cutting HUD: could not find the 'Circle' image under the ship wind indicator.");
                    failedHud = hud;
                    return false;
                }

                Color tint = circleImage.color;
                Color shadeColor = new Color(tint.r * RingLitBrightness, tint.g * RingLitBrightness, tint.b * RingLitBrightness, tint.a);
                starboardShade = CreateShade("ImpactfulSkills_VoyagerCuttingStarboard", circle, shadeColor, true);
                portShade = CreateShade("ImpactfulSkills_VoyagerCuttingPort", circle, shadeColor, false);
                return true;
            }

            private static Image CreateShade(string name, Transform circle, Color color, bool clockwise) {
                GameObject shade = new GameObject(name, typeof(RectTransform));
                shade.layer = circle.gameObject.layer;
                RectTransform rect = (RectTransform)shade.transform;
                rect.SetParent(circle.parent, false);
                // Just above the ring, below the wind icon.
                rect.SetSiblingIndex(circle.GetSiblingIndex() + 1);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.sizeDelta = Vector2.zero;
                rect.anchoredPosition = Vector2.zero;

                Image image = shade.AddComponent<Image>();
                image.sprite = GetRingSprite();
                image.color = color;
                image.raycastTarget = false;
                image.type = Image.Type.Filled;
                image.fillMethod = Image.FillMethod.Radial360;
                image.fillOrigin = (int)Image.Origin360.Top;
                image.fillClockwise = clockwise;
                image.enabled = false;
                return image;
            }

            // A plain white copy of the ring's band. The ring's own sprite has the dark arc painted in, and tinting an
            // image can only darken it.
            private static Sprite GetRingSprite() {
                if (ringSprite != null) { return ringSprite; }

                const int size = 256;
                float half = size / 2f;
                Color32[] pixels = new Color32[size * size];
                for (int y = 0; y < size; y++) {
                    for (int x = 0; x < size; x++) {
                        float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                        // Roughly one texel of anti-aliasing on each edge of the band.
                        float alpha = Mathf.Clamp01((distance - RingInnerRadius) * half + 0.5f) * Mathf.Clamp01((RingOuterRadius - distance) * half + 0.5f);
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                    }
                }
                Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) {
                    name = "ImpactfulSkills_VoyagerRing",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                ringSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                return ringSprite;
            }
        }

        [HarmonyPatch(typeof(Minimap), nameof(Minimap.Explore), typeof(Vector3), typeof(float))]
        private class VoyagerNotSoBlindWhileSailingPatch {
            private static void Prefix(ref float radius) {
                if (ValConfig.EnableVoyager.Value == true && Player.m_localPlayer != null && Player.m_localPlayer.m_attachedToShip == true && Player.m_localPlayer.IsAttached()) {
                    radius *= (Player.m_localPlayer.GetBonusSkillFactor(VoyagingSkill, ValConfig.VoyagerBonusesPastLevel100) * ValConfig.VoyagerIncreaseExplorationRadius.Value) + 1f;
                }
            }
        }
    }
}
