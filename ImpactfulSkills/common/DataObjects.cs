using UnityEngine;

namespace ImpactfulSkills.common {
    internal static class DataObjects {

        internal class XPIncreaseRequest {
            // Requests come from clients, and the server looks up every player in the range. No setting goes past 100.
            internal const float MaxRange = 100f;

            public Vector3 Location;
            public float Range;
            public Skills.SkillType Skill;
            public float Amount;

            internal ZPackage ToPackage() {
                ZPackage pkg = new ZPackage();
                pkg.Write(Location);
                pkg.Write(Range);
                pkg.Write((int)Skill);
                pkg.Write(Amount);
                return pkg;
            }

            internal static XPIncreaseRequest FromPackage(ZPackage pkg) {
                pkg.SetPos(0);
                return new XPIncreaseRequest {
                    Location = pkg.ReadVector3(),
                    Range = Mathf.Clamp(pkg.ReadSingle(), 0f, MaxRange),
                    Skill = (Skills.SkillType)pkg.ReadInt(),
                    Amount = pkg.ReadSingle()
                };
            }
        }
    }
}
