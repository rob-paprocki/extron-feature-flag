using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Reflection;
using Extron.Features.Contracts;

namespace Extron.Features.Factory
{
    // Add-only MEF dropin. Extron.Features.FeaturesProvider._Compose() builds an
    // AssemblyCatalog over "Extron.Features.Factory.dll" next to Extron.Features.dll
    // and satisfies its [Import(typeof(IUserFeatures))] from this [Export]. No shipped
    // file is modified. Version/namespace-agnostic: binds Contracts by name+version
    // 5.4.0.0 and discovers flag keys via reflection.
    [Export(typeof(IUserFeatures))]
    public class AllEnabledUserFeatures : IUserFeatures
    {
        // Flags left OFF by default, chosen from what the decompiled apps actually do
        // with them. Two put a device at risk: ignore-firmware-capability-check makes the
        // app skip the firmware-capability check and use features the firmware may not
        // have, and tb-allow-unknown-devices makes Toolbelt send commands to devices it
        // doesn't recognize. bypass-hardware-verification skips the build/upload hardware
        // check, and allow-internal-metrics is telemetry (not wired up in current builds,
        // off for good measure). gcp-allow-json-export adds GC Pro's Export->JSON item,
        // whose export always runs a project-repair pass; that repair touches WPF UI on a
        // threadpool thread and throws "The calling thread must be STA", crashing GC Pro.
        // The defect is in GC Pro's own threading, so we keep the entry point off.
        // Everything else is on. Turn one on only on purpose, by editing this set and
        // rebuilding.
        private static readonly HashSet<string> _denied = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ignore-firmware-capability-check",
            "tb-allow-unknown-devices",
            "bypass-hardware-verification",
            "allow-internal-metrics",
            "gcp-allow-json-export",
        };

        private readonly Dictionary<string, bool> _all = BuildAllFlags();

        public UserFeatureClientStateEnum Status => UserFeatureClientStateEnum.Ready;
        public UserFeaturesClientInitialStatusEnum InitialOnlineStatus => UserFeaturesClientInitialStatusEnum.Online;
        public bool Online => true;
        public bool this[string flagName] => flagName == null || !_denied.Contains(flagName);
        public DateTime? LastCheckIn => DateTime.Now;
        public string UserName { get; set; } = "FeatureFlagMode";
        public Dictionary<string, bool> AllFlags => _all;

        // Enumerate the shipped Contracts' FeatureFlagKeys consts (any namespace) so the
        // in-app Feature Flag manager lists them, each with the same on/off value the
        // indexer returns (everything on except the default-off set above).
        private static Dictionary<string, bool> BuildAllFlags()
        {
            var dict = new Dictionary<string, bool>();
            try
            {
                Assembly asm = typeof(IUserFeatures).Assembly;
                Type[] types;
                try { types = asm.GetTypes(); }
                catch (ReflectionTypeLoadException ex) { types = ex.Types.Where(t => t != null).ToArray(); }
                foreach (var t in types)
                {
                    if (t == null || t.Name != "FeatureFlagKeys") continue;
                    foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy))
                    {
                        if (f.FieldType != typeof(string)) continue;
                        string v = null;
                        try
                        {
                            if (f.IsLiteral && !f.IsInitOnly) v = (string)f.GetRawConstantValue();
                            else if (f.IsInitOnly) v = (string)f.GetValue(null);
                        }
                        catch { }
                        if (!string.IsNullOrEmpty(v)) dict[v] = true;
                    }
                }
            }
            catch { }
            foreach (var k in _denied) dict[k] = false;
            return dict;
        }
    }
}
