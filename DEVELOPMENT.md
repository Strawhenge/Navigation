# Development setup

The package itself (`Strawhenge.Navigation.Unity/Assets/Package`) has no third-party assets and works from a plain clone. The development project around it (`Assets/Development`, with the `Main` scene and the Y Bot character) uses animations that can't be published in this public repository, so they come from two other places.

## 1. Mixamo assets: private submodule

The Mixamo character (`Y Bot.fbx`) and its animations are in a private repository, [Strawhenge/Navigation-Development](https://github.com/Strawhenge/Navigation-Development), checked out as a submodule at `Strawhenge.Navigation.Unity/Assets/Development/ThirdParty`.

Clone with submodules:

```
git clone --recurse-submodules https://github.com/Strawhenge/Navigation.git
```

or, in an existing clone:

```
git submodule update --init
```

You need access to the private repository. Without it the package and its tests still work, but the development scene's character has no model or animations.

After pulling, run `git submodule update` if the submodule's commit has changed (or set `git config submodule.recurse true` so pulls do it for you). To change the Mixamo assets, commit and push inside `ThirdParty` first, then commit the new submodule commit in this repository.

## 2. Kevin Iglesias Human Basic Motions: Asset Store

The strafing animations come from Kevin Iglesias's **Human Basic Motions** on the Unity Asset Store. Add it to your account, then in Unity open **Window → Package Manager → My Assets**, download it and import it. It goes in `Assets/Kevin Iglesias`, which is git-ignored.

Asset Store licences don't allow the assets in a public repository, so only their `.meta` files may ever be committed, and only if the development setup changes their import settings. If that happens and an import or update overwrites them, restore the committed ones:

```
git checkout -- "Strawhenge.Navigation.Unity/Assets/Kevin Iglesias"
```

## Why

- **Mixamo:** the files may be used in projects and shared within a team, but not redistributed as raw files, so they live in a private repository. Their `.meta` files go with them, so the references in the Animator controller and prefabs keep their GUIDs.
- **Asset Store:** the licence is per seat, and assets can't be published in public repositories. Each developer imports the pack from their own account.
