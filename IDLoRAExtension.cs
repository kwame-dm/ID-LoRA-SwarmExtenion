using FreneticUtilities.FreneticExtensions;
using Newtonsoft.Json.Linq;
using SwarmUI.Builtin_ComfyUIBackend;
using SwarmUI.Core;
using SwarmUI.Text2Image;
using SwarmUI.Utils;

namespace IDLoRAExtension;

public class IDLoRAExtension : Extension
{
    public static T2IParamGroup IDLoRAGroup;

    public static T2IRegisteredParam<string> SelectedLoRA;

    public static T2IRegisteredParam<bool> EnsureSingleIDLoRA;

    public static T2IRegisteredParam<double> IdentityGuidanceScale, ReferenceStartPercent, ReferenceEndPercent, LoRAWeight;

    public override void OnInit()
    {
        ExtensionAuthor = "kwame-dm";
        Description = "Adds LTX 2.x ID-LoRA controls and validation for SwarmUI video generation.";
        License = "MIT";
        Tags = ["parameters", "video"];

        InstallableFeatures.RegisterInstallableFeature(new(
            "LTX2 ID-LoRA Reference Audio",
            "ltxv_reference_audio",
            "https://github.com/ID-LoRA/ID-LoRA-LTX2.3-ComfyUI",
            "ID-LoRA",
            "Newer ComfyUI builds include LTXVReferenceAudio natively. If your backend is missing it, update ComfyUI first, or install this fallback ID-LoRA custom-node package. Restart or refresh the backend after installing.\nDo you wish to install?"));
        ComfyUIBackendExtension.NodeToFeatureMap["LTXVReferenceAudio"] = "ltxv_reference_audio";

        IDLoRAGroup = new("ID-LoRA", Toggles: true, Open: false, IsAdvanced: false, Description: "(1) You need the LTX-2.3+ base model (see https://github.com/mcmonkeyprojects/SwarmUI/blob/master/docs/Video%20Model%20Support.md#lightricks-ltx-video-2). (2) Download once and save the LoRAs CelebVHQ: https://huggingface.co/AviadDahan/LTX-2.3-ID-LoRA-CelebVHQ-3K and TalkVid: https://huggingface.co/AviadDahan/LTX-2.3-ID-LoRA-TalkVid-3K to your LoRAs folder.  (3) The UI provides controls for LTX 2.x ID-LoRA reference-audio conditioning. Turn on this ID-LoRA group, set Swarm's normal Video Audio Reference, use an LTX 2.x video model, and either select an ID-LoRA here or add one in Swarm's normal LoRA list. (4) Image-to-video is the recommended identity-preserving mode: set Image Creativity to 0 so the first frame remains the visual identity anchor. (5) Text-to-video may also work. (6) Use ID-LoRA voice/reference-audio mode, but visual identity is not anchored without a first frame. (7) Use Video Audio Reference for the short speaker/voice identity clip; do not use Video Audio Input for ID-LoRA reference voice. If the backend is missing LTXVReferenceAudio, Swarm can offer an installer for the fallback ID-LoRA ComfyUI custom nodes; updating Swarm/ComfyUI may work too. For LTX-2.3 ID-LoRA, use the full/dev LTX-2.3 base model. The ID-LoRA docs list ltx-2.3-22b-dev as the base, and local testing distilled LTX model did not generate good results on my machine.");
        SelectedLoRA = T2IParamTypes.Register<string>(new("[ID-LoRA] LoRA", "Optionally auto-apply one installed ID-LoRA. Leave as None if you already selected one in Swarm's LoRA list. If no ID-LoRA appears here, download at least one into the Swarm LoRAs folder, then refresh. CelebVHQ: https://huggingface.co/AviadDahan/LTX-2.3-ID-LoRA-CelebVHQ-3K. TalkVid: https://huggingface.co/AviadDahan/LTX-2.3-ID-LoRA-TalkVid-3K. CelebVHQ was trained on the smaller CelebV-HQ set (2,963 pairs, 1,959 videos, 872 speakers, 512x512) and is a good first choice for clean celebrity-style talking-head identity tests. TalkVid was trained on the larger TalkVid set (11,470 pairs, 5,803 videos, 1,973 speakers, source 1080p/4K with 512x512 latents) and may generalize better to varied talking-video material.",
            "None", Group: IDLoRAGroup, FeatureFlag: "video,ltxv_reference_audio", OrderPriority: 1, GetValues: _ => InstalledIDLoRAOptions()));
        LoRAWeight = T2IParamTypes.Register<double>(new("[ID-LoRA] LoRA Weight", "Weight used when the ID-LoRA selector auto-applies a LoRA.",
            "1", Min: -20, Max: 20, Step: 0.05, Group: IDLoRAGroup, FeatureFlag: "video,ltxv_reference_audio", OrderPriority: 2, DependNonDefault: SelectedLoRA.Type.ID, Examples: ["0.7", "1", "1.2"]));
        EnsureSingleIDLoRA = T2IParamTypes.Register<bool>(new("[ID-LoRA] Ensure Single LoRA", "When enabled, the extension prevents multiple ID-LoRA weights from being applied in one request by name. This avoids garbled output after Reuse Parameters restores both the dedicated [ID-LoRA] LoRA dropdown and Swarm's normal LoRA list. If [ID-LoRA] LoRA is set to CelebVHQ or TalkVid, that dropdown value wins: existing ID-LoRA entries in Swarm's normal LoRA list are removed, then the selected ID-LoRA is added back once so Swarm can load it normally. If [ID-LoRA] LoRA is None, Swarm's normal LoRA list is allowed, but it must contain exactly one distinct ID-LoRA; exact duplicates are removed and different ID-LoRAs such as CelebVHQ plus TalkVid produce a clear error. Disable this only for deliberate experiments that intentionally stack multiple ID-LoRA weights.",
            "true", IgnoreIf: "true", Group: IDLoRAGroup, FeatureFlag: "video,ltxv_reference_audio", OrderPriority: 3));
        IdentityGuidanceScale = T2IParamTypes.Register<double>(new("[ID-LoRA] Identity Guidance", "Identity guidance scale passed to LTXVReferenceAudio. The ID-LoRA examples use 3.0 as the default.",
            "3", Min: 0, Max: 20, Step: 0.1, Group: IDLoRAGroup, FeatureFlag: "video,ltxv_reference_audio", OrderPriority: 4, Examples: ["1.5", "3", "5"]));
        ReferenceStartPercent = T2IParamTypes.Register<double>(new("[ID-LoRA] Reference Start", "Start percentage for the reference-audio identity guidance.",
            "0", Min: 0, Max: 1, Step: 0.05, Group: IDLoRAGroup, FeatureFlag: "video,ltxv_reference_audio", OrderPriority: 5, Examples: ["0", "0.1", "0.25"]));
        ReferenceEndPercent = T2IParamTypes.Register<double>(new("[ID-LoRA] Reference End", "End percentage for the reference-audio identity guidance.",
            "1", Min: 0, Max: 1, Step: 0.05, Group: IDLoRAGroup, FeatureFlag: "video,ltxv_reference_audio", OrderPriority: 6, Examples: ["0.75", "0.9", "1"]));

        WorkflowGenerator.AltImageToVideoPreHandlers.Add(PreImageToVideo);
        WorkflowGenerator.AltImageToVideoPostHandlers.Add(PostImageToVideo);
        WorkflowGenerator.AddStep(PreTextToVideo, -16);
        WorkflowGenerator.AddStep(PostTextToVideo, -5.95);
    }

    public override void OnShutdown()
    {
        WorkflowGenerator.AltImageToVideoPreHandlers.Remove(PreImageToVideo);
        WorkflowGenerator.AltImageToVideoPostHandlers.Remove(PostImageToVideo);
        WorkflowGenerator.Steps.RemoveAll(s => s.Action == PreTextToVideo || s.Action == PostTextToVideo);
    }

    public static void PreImageToVideo(WorkflowGenerator.ImageToVideoGenInfo info)
    {
        if (!IsEnabled(info.Generator))
        {
            return;
        }
        RequireLTX2VideoModel(info);
        if (!info.Generator.UserInput.TryGet(T2IParamTypes.VideoAudioReference, out _))
        {
            throw new SwarmUserErrorException("ID-LoRA is enabled, but Video Audio Reference is empty. Add the reference audio in Swarm's existing Video Audio Reference field.");
        }
        if (info.Generator.UserInput.TryGet(T2IParamTypes.VideoAudioInput, out _))
        {
            throw new SwarmUserErrorException("ID-LoRA uses Video Audio Reference as the speaker/voice identity clip. Clear Video Audio Input, or disable ID-LoRA for this request.");
        }
        ApplySelectedLoRAOrValidate(info.Generator);
    }

    public static void PostImageToVideo(WorkflowGenerator.ImageToVideoGenInfo info)
    {
        if (!IsEnabled(info.Generator))
        {
            return;
        }
        PatchReferenceAudioNodes(info.Generator);
    }

    public static void PreTextToVideo(WorkflowGenerator generator)
    {
        if (!IsEnabled(generator) || !IsTextToVideoMode(generator))
        {
            return;
        }
        RequireLTX2BaseModel(generator);
        RequireReferenceAudioInputs(generator);
        ApplySelectedLoRAOrValidate(generator);
    }

    public static void PostTextToVideo(WorkflowGenerator generator)
    {
        if (!IsEnabled(generator) || !IsTextToVideoMode(generator))
        {
            return;
        }
        PatchReferenceAudioNodes(generator);
    }

    public static void PatchReferenceAudioNodes(WorkflowGenerator generator)
    {
        double start = generator.UserInput.Get(ReferenceStartPercent, 0.0);
        double end = generator.UserInput.Get(ReferenceEndPercent, 1.0);
        if (start > end)
        {
            throw new SwarmUserErrorException("ID-LoRA Reference Start cannot be greater than Reference End.");
        }
        int patched = 0;
        foreach (JProperty nodeProp in generator.Workflow.Properties())
        {
            if (nodeProp.Value is not JObject node || node["class_type"]?.ToString() != "LTXVReferenceAudio")
            {
                continue;
            }
            if (node["inputs"] is not JObject inputs)
            {
                continue;
            }
            inputs["identity_guidance_scale"] = generator.UserInput.Get(IdentityGuidanceScale, 3.0);
            inputs["start_percent"] = start;
            inputs["end_percent"] = end;
            patched++;
        }
        if (patched == 0)
        {
            throw new SwarmUserErrorException("ID-LoRA expected Swarm to generate LTXVReferenceAudio, but the node was not present. Make sure the backend has the LTX 2.x Comfy nodes and a Video Audio Reference was provided.");
        }
    }

    public static void ApplySelectedLoRAOrValidate(WorkflowGenerator generator)
    {
        string selected = generator.UserInput.Get(SelectedLoRA, "None");
        bool ensureSingle = generator.UserInput.Get(EnsureSingleIDLoRA, true);
        if (!IsNone(selected))
        {
            EnsureSelectedLoRAExists(selected);
            if (ensureSingle)
            {
                SetSingleIDLoRAForRequest(generator, selected, generator.UserInput.Get(LoRAWeight, 1.0));
            }
            else
            {
                AddLoRAIfMissing(generator, selected, generator.UserInput.Get(LoRAWeight, 1.0));
            }
        }
        else if (ensureSingle)
        {
            EnsureSingleManualIDLoRA(generator);
        }
        if (!RequestHasIDLoRA(generator))
        {
            throw new SwarmUserErrorException("ID-LoRA is enabled, but no ID-LoRA is selected. Pick one in [ID-LoRA] LoRA or select an ID-LoRA in Swarm's normal LoRA list.");
        }
    }

    public static void RequireReferenceAudioInputs(WorkflowGenerator generator)
    {
        if (!generator.UserInput.TryGet(T2IParamTypes.VideoAudioReference, out _))
        {
            throw new SwarmUserErrorException("ID-LoRA is enabled, but Video Audio Reference is empty. Add the reference audio in Swarm's existing Video Audio Reference field.");
        }
        if (generator.UserInput.TryGet(T2IParamTypes.VideoAudioInput, out _))
        {
            throw new SwarmUserErrorException("ID-LoRA uses Video Audio Reference as the speaker/voice identity clip. Clear Video Audio Input, or disable ID-LoRA for this request.");
        }
    }

    public static bool IsEnabled(WorkflowGenerator generator)
    {
        return generator.UserInput.TryGet(IdentityGuidanceScale, out _);
    }

    public static void RequireLTX2VideoModel(WorkflowGenerator.ImageToVideoGenInfo info)
    {
        string compat = info.VideoModel?.ModelClass?.CompatClass?.ID;
        if (compat != "lightricks-ltx-video-2")
        {
            string modelName = info.VideoModel?.Name ?? "(None)";
            throw new SwarmUserErrorException($"ID-LoRA requires an LTX 2.x video model. Current Video Model '{modelName}' has compat '{compat ?? "unknown"}'.");
        }
    }

    public static void RequireLTX2BaseModel(WorkflowGenerator generator)
    {
        T2IModel model = generator.UserInput.Get(T2IParamTypes.Model);
        string compat = model?.ModelClass?.CompatClass?.ID;
        if (compat != "lightricks-ltx-video-2")
        {
            string modelName = model?.Name ?? "(None)";
            throw new SwarmUserErrorException($"ID-LoRA text-to-video requires an LTX 2.x base model. Current Model '{modelName}' has compat '{compat ?? "unknown"}'.");
        }
    }

    public static bool IsTextToVideoMode(WorkflowGenerator generator)
    {
        if (generator.UserInput.TryGet(T2IParamTypes.VideoModel, out _))
        {
            return false;
        }
        if (!generator.UserInput.TryGet(T2IParamTypes.Text2VideoFrames, out _))
        {
            return false;
        }
        T2IModel model = generator.UserInput.Get(T2IParamTypes.Model);
        return model?.ModelClass?.CompatClass?.ID == "lightricks-ltx-video-2";
    }

    public static List<string> InstalledIDLoRAOptions()
    {
        List<string> result = ["None///Do not auto-apply"];
        if (!Program.T2IModelSets.TryGetValue("LoRA", out T2IModelHandler handler))
        {
            return result;
        }
        result.AddRange(handler.AllModelNames.Where(IsIDLoRAName).OrderBy(n => n).Select(n => $"{n}///{n}"));
        if (result.Count == 1)
        {
            result.Add("None///No installed ID-LoRA found");
        }
        return result;
    }

    public static bool RequestHasIDLoRA(WorkflowGenerator generator)
    {
        if (!generator.UserInput.TryGet(T2IParamTypes.Loras, out List<string> loras))
        {
            return false;
        }
        return loras.Any(IsIDLoRAName);
    }

    public static void SetSingleIDLoRAForRequest(WorkflowGenerator generator, string lora, double weight)
    {
        List<string> loras = generator.UserInput.Get(T2IParamTypes.Loras, []) ?? [];
        List<string> weights = generator.UserInput.Get(T2IParamTypes.LoraWeights, []) ?? [];
        List<string> tencWeights = generator.UserInput.Get(T2IParamTypes.LoraTencWeights, []) ?? [];
        List<string> confinements = generator.UserInput.Get(T2IParamTypes.LoraSectionConfinement, []) ?? [];
        List<string> newLoras = [];
        List<string> newWeights = [];
        List<string> newTencWeights = [];
        List<string> newConfinements = [];
        for (int i = 0; i < loras.Count; i++)
        {
            string existing = loras[i];
            if (IsIDLoRAName(existing))
            {
                continue;
            }
            newLoras.Add(existing);
            newWeights.Add(i < weights.Count ? weights[i] : "1");
            newTencWeights.Add(i < tencWeights.Count ? tencWeights[i] : newWeights[^1]);
            newConfinements.Add(i < confinements.Count ? confinements[i] : "-1");
        }
        string weightText = weight.ToString(System.Globalization.CultureInfo.InvariantCulture);
        newLoras.Add(lora);
        newWeights.Add(weightText);
        newTencWeights.Add(weightText);
        newConfinements.Add("-1");
        SetLoRALists(generator, newLoras, newWeights, newTencWeights, newConfinements);
    }

    public static void AddLoRAIfMissing(WorkflowGenerator generator, string lora, double weight)
    {
        List<string> loras = generator.UserInput.Get(T2IParamTypes.Loras, []) ?? [];
        string key = NormalizeLoRAName(lora);
        if (loras.Any(existing => NormalizeLoRAName(existing) == key))
        {
            return;
        }
        List<string> weights = generator.UserInput.Get(T2IParamTypes.LoraWeights, []) ?? [];
        List<string> tencWeights = generator.UserInput.Get(T2IParamTypes.LoraTencWeights, []) ?? [];
        List<string> confinements = generator.UserInput.Get(T2IParamTypes.LoraSectionConfinement, []) ?? [];
        string weightText = weight.ToString(System.Globalization.CultureInfo.InvariantCulture);
        loras = [.. loras, lora];
        weights = [.. FillList(weights, loras.Count - 1, "1"), weightText];
        tencWeights = [.. FillList(tencWeights, loras.Count - 1, weights), weightText];
        confinements = [.. FillList(confinements, loras.Count - 1, "-1"), "-1"];
        SetLoRALists(generator, loras, weights, tencWeights, confinements);
    }

    public static void EnsureSingleManualIDLoRA(WorkflowGenerator generator)
    {
        List<string> loras = generator.UserInput.Get(T2IParamTypes.Loras, []) ?? [];
        if (loras.Count <= 1)
        {
            return;
        }
        List<string> weights = generator.UserInput.Get(T2IParamTypes.LoraWeights, []) ?? [];
        List<string> tencWeights = generator.UserInput.Get(T2IParamTypes.LoraTencWeights, []) ?? [];
        List<string> confinements = generator.UserInput.Get(T2IParamTypes.LoraSectionConfinement, []) ?? [];
        List<string> newLoras = [];
        List<string> newWeights = [];
        List<string> newTencWeights = [];
        List<string> newConfinements = [];
        HashSet<string> seenIDLoRAs = new(StringComparer.OrdinalIgnoreCase);
        List<string> distinctIDLoRAs = [];
        bool changed = false;
        for (int i = 0; i < loras.Count; i++)
        {
            string existing = loras[i];
            if (IsIDLoRAName(existing))
            {
                string key = NormalizeLoRAName(existing);
                if (!seenIDLoRAs.Add(key))
                {
                    changed = true;
                    continue;
                }
                distinctIDLoRAs.Add(existing);
            }
            newLoras.Add(existing);
            newWeights.Add(i < weights.Count ? weights[i] : "1");
            newTencWeights.Add(i < tencWeights.Count ? tencWeights[i] : newWeights[^1]);
            newConfinements.Add(i < confinements.Count ? confinements[i] : "-1");
        }
        if (distinctIDLoRAs.Count > 1)
        {
            throw new SwarmUserErrorException($"ID-LoRA found multiple different ID-LoRA models in Swarm's normal LoRA list: {string.Join(", ", distinctIDLoRAs)}. Select exactly one, or choose one in the [ID-LoRA] LoRA dropdown. To intentionally stack ID-LoRAs, disable [ID-LoRA] Ensure Single LoRA.");
        }
        if (!changed)
        {
            return;
        }
        SetLoRALists(generator, newLoras, newWeights, newTencWeights, newConfinements);
    }

    public static List<string> FillList(List<string> list, int count, string defaultValue)
    {
        List<string> result = [.. list.Take(count)];
        while (result.Count < count)
        {
            result.Add(defaultValue);
        }
        return result;
    }

    public static List<string> FillList(List<string> list, int count, List<string> defaults)
    {
        List<string> result = [.. list.Take(count)];
        while (result.Count < count)
        {
            result.Add(result.Count < defaults.Count ? defaults[result.Count] : "1");
        }
        return result;
    }

    public static void SetLoRALists(WorkflowGenerator generator, List<string> loras, List<string> weights, List<string> tencWeights, List<string> confinements)
    {
        generator.UserInput.Set(T2IParamTypes.Loras, loras);
        generator.UserInput.Set(T2IParamTypes.LoraWeights, weights);
        generator.UserInput.Set(T2IParamTypes.LoraTencWeights, tencWeights);
        generator.UserInput.Set(T2IParamTypes.LoraSectionConfinement, confinements);
    }

    public static void EnsureSelectedLoRAExists(string lora)
    {
        if (!Program.T2IModelSets.TryGetValue("LoRA", out T2IModelHandler handler) || handler.GetModel(lora) is null)
        {
            throw new SwarmUserErrorException($"Selected ID-LoRA '{lora}' was not found in Swarm's LoRA model list. Refresh models or reinstall the LoRA.");
        }
    }

    public static bool IsIDLoRAName(string name)
    {
        string lower = name.ToLowerFast();
        return lower.Contains("id-lora") || lower.Contains("idlora");
    }

    public static string NormalizeLoRAName(string name)
    {
        string result = (name ?? "").Replace('\\', '/').Trim();
        if (result.EndsWith(".safetensors", StringComparison.OrdinalIgnoreCase))
        {
            result = result[..^".safetensors".Length];
        }
        return result.ToLowerInvariant();
    }

    public static bool IsNone(string value)
    {
        return string.IsNullOrWhiteSpace(value) || value == "None" || value.StartsWith("None///");
    }
}
