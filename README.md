# ID-LoRA SwarmUI Extension

Author: `kwame-dm`

This is a small SwarmUI extension for using the ID-LoRA LTX 2.x reference-audio workflow from Swarm's normal video UI.

The extension does not replace Swarm's video controls. It only adds the ID-LoRA-specific options, validation, and LoRA selection helpers.

## What This Extension Changes

This extension is intentionally limited in scope. It does not actively install, download, or modify files on a user's computer.

When loaded, it:

- registers ID-LoRA parameters in SwarmUI
- registers a missing-node installable feature entry for Swarm's existing installer UI
- maps `LTXVReferenceAudio` to a Swarm backend feature flag
- validates generation requests when the `ID-LoRA` group is enabled
- optionally adds an already-installed ID-LoRA to the current request
- patches the in-memory ComfyUI workflow JSON for the current generation
- hooks and unhooks itself from Swarm's workflow generator

It does not:

- download LoRAs
- download base models
- install ComfyUI nodes by itself
- modify SwarmUI core code
- modify ComfyUI source code
- write model files
- change user settings
- save or modify workflows on disk

The installable feature registration only makes Swarm aware of a fallback custom-node package for missing `LTXVReferenceAudio` support. Any actual install action should still go through Swarm's normal user-facing installer flow.

## Install

Copy this folder into your SwarmUI extensions folder:

```text
SwarmUI/src/Extensions/ID-LoRA-SwarmExtenion/
```

The folder should contain:

```text
IDLoRAExtension.csproj
IDLoRAExtension.cs
README.md
```

Then build or restart SwarmUI so the extension is loaded.

## Requirements

- SwarmUI with a ComfyUI backend.
- An LTX 2.x video model. For the LTX-2.3 ID-LoRA weights, use the full/dev LTX-2.3 base model.
- ComfyUI support for `LTXVReferenceAudio`.
- One of the LTX-2.3 ID-LoRA `.safetensors` files.

Newer ComfyUI builds may already include `LTXVReferenceAudio`. If the backend is missing it, this extension registers a Swarm installable feature for the fallback ID-LoRA ComfyUI custom-node package.

The base LTX video model is not downloaded by this extension. Users should install the base model themselves.

For LTX-2.3, use `ltx-2.3-22b-dev` or an equivalent full/dev base checkpoint as the main model. Local testing confirmed that the ID-LoRA workflow does not behave properly when the distilled model is used as the main checkpoint. Distilled LoRA files are intended for refinement/upscaling, not as the primary base model for this extension.

## LoRA Files

Download one or both LoRAs:

- CelebVHQ: https://huggingface.co/AviadDahan/LTX-2.3-ID-LoRA-CelebVHQ-3K
- TalkVid: https://huggingface.co/AviadDahan/LTX-2.3-ID-LoRA-TalkVid-3K

Place the `.safetensors` files under one of Swarm's configured LoRA model folders. A subfolder is fine, for example:

```text
Models/Lora/LTX2/ID-LoRA-CelebVHQ-LTX2.3-3K.safetensors
Models/Lora/LTX2/ID-LoRA-TalkVid-LTX2.3-3K.safetensors
```

After adding files, refresh Swarm's model list or restart Swarm.

## LoRA Detection

The `[ID-LoRA] LoRA` dropdown only shows installed LoRA models whose displayed Swarm model name contains:

```text
id-lora
idlora
```

This matches the official filenames. If a user renames a LoRA to something like `celebvhq_ltx23.safetensors`, Swarm may still find it in the normal LoRA list, but this extension will not recognize it as an ID-LoRA.

If the dropdown is empty, check that:

- the file is under a configured Swarm LoRA folder
- the model list has been refreshed
- the filename or path contains `id-lora` or `idlora`

## Usage

In Swarm's image-to-video UI:

1. Select an LTX 2.x video model.
2. Set the input image as usual.
3. Set `Image Creativity` to `0`.
4. Put the speaker/voice identity clip in `Video Audio Reference`.
5. Do not use `Video Audio Input` for the ID-LoRA reference voice.
6. Turn on the `ID-LoRA` group.
7. Select an ID-LoRA in `[ID-LoRA] LoRA`, or add one manually in Swarm's normal LoRA list.

The extension will validate that an LTX 2.x model, a video audio reference, and an ID-LoRA are present before generation.

## Single LoRA Guard

Swarm loads ID-LoRA weights through its normal LoRA mechanism. That means when `[ID-LoRA] LoRA` is selected, the extension adds that LoRA to Swarm's normal LoRA request internally.

The `[ID-LoRA] Ensure Single LoRA` checkbox is enabled by default to avoid garbled output from duplicate or conflicting ID-LoRA weights, especially after using `Reuse Parameters`.

When `[ID-LoRA] Ensure Single LoRA` is enabled:

- if `[ID-LoRA] LoRA` is set to CelebVHQ or TalkVid, the dropdown wins
- existing ID-LoRA entries in Swarm's normal LoRA list are removed
- the dropdown-selected ID-LoRA is added back once so Swarm can load it
- if `[ID-LoRA] LoRA` is `None`, Swarm's normal LoRA list may be used instead
- exact duplicate ID-LoRAs in Swarm's normal LoRA list are removed
- different ID-LoRAs, such as CelebVHQ plus TalkVid, produce a clear validation error

Disable `[ID-LoRA] Ensure Single LoRA` only for deliberate experiments that intentionally stack multiple ID-LoRA weights. In normal use, leave it enabled.

## Text-To-Video

The extension also supports an experimental LTX 2.x text-to-video mode.

For text-to-video:

1. Select an LTX 2.x model as the main `Model`.
2. Enable Swarm's `Text To Video` group and set the frame count as usual.
3. Put the speaker/voice identity clip in `Video Audio Reference`.
4. Do not use `Video Audio Input` for the ID-LoRA reference voice.
5. Turn on the `ID-LoRA` group.
6. Select an ID-LoRA in `[ID-LoRA] LoRA`, or add one manually in Swarm's normal LoRA list.

Text-to-video mode applies the reference-audio voice conditioning, but it does not have a first-frame visual identity anchor. For best face/visual identity preservation, use image-to-video.

## LoRA Choices

`CelebVHQ` was trained on the smaller CelebV-HQ set and is a good first choice for clean celebrity-style talking-head tests.

`TalkVid` was trained on a larger and more varied talking-video dataset, so it may generalize better to varied material.

Both are worth testing for a given source image and voice reference.
