# Development setup

The package itself (`Strawhenge.Navigation.Unity/Assets/Package`) has no third-party assets and works from a plain clone. The development project around it (`Assets/Development`, with the `Main` scene and the Y Bot character) uses animations that can't be published in this public repository, so they come from two other places.

## 1. Mixamo assets: private submodule

The Mixamo character (`Y Bot.fbx`) and its animations, and the Kevin Iglesias animations (below), are in a private repository, [Strawhenge/Navigation-Development](https://github.com/Strawhenge/Navigation-Development), checked out as a submodule at `Strawhenge.Navigation.Unity/Assets/Development/ThirdParty`.

Clone with submodules:

```
git clone --recurse-submodules https://github.com/Strawhenge/Navigation.git
```

or, in an existing clone:

```
git submodule update --init
```

You need access to the private repository. Without it the package and its tests still work, but the development scene's character has no model or animations.

After pulling, run `git submodule update` if the submodule's commit has changed (or set `git config submodule.recurse true` so pulls do it for you). To change these assets, commit and push inside `ThirdParty` first, then commit the new submodule commit in this repository.

## 2. Kevin Iglesias Human Basic Motions: Asset Store pack, copied into the submodule

The strafing animations (and the override example's clips) come from Kevin Iglesias's **Human Basic Motions** on the Unity Asset Store. Development doesn't use the pack where it imports (`Assets/Kevin Iglesias`, git-ignored): the clips it uses are copied into the submodule at `ThirdParty/Kevin Iglesias`, under the same paths as in the pack, along with the `HumanM_Model` / `HumanF_Model` models and the `Human Body Full Mask` their import settings copy from. So you don't need to import the pack to run the development scene.

The copies keep the originals' import settings: their `.meta` files are the pack's, with new GUIDs, so they don't clash with the pack if it's imported too. To use another clip from the pack, copy the file and its `.meta` into `ThirdParty/Kevin Iglesias` under the same path, give the `.meta` a new GUID (and point any reference to the models or mask at the copies' GUIDs), and reference only the copy. Nothing in `Assets/Development` should reference `Assets/Kevin Iglesias`.

## Why

- **Mixamo:** the files may be used in projects and shared within a team, but not redistributed as raw files, so they live in a private repository. Their `.meta` files go with them, so the references in the Animator controller and prefabs keep their GUIDs.
- **Asset Store:** assets can't be published in public repositories, so the copies live in the private one. The licence is per seat: everyone with access to the private repository needs the pack on their own account.
