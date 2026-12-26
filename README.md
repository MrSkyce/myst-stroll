# Myst Stroll

Se promener librement sur l'île de Myst dans Unity, à partir de **sa propre copie installée** de *realMyst: Masterpiece Edition*.

Ce dépôt ne contient que des outils et des scripts : **aucun modèle, texture ou autre fichier du jeu**. Chacun les extrait de son installation, pour un usage personnel. Ce projet n'est pas affilié à Cyan.

## Prérequis

- *realMyst: Masterpiece Edition* installé
- Unity 6 (6000.0 LTS)
- Python 3.12

## Installation

```sh
python3 -m venv tools/venv
tools/venv/bin/pip install UnityPy numpy Pillow
tools/venv/bin/python tools/export_gltf.py "<dossier du jeu>/realMyst_Data" MystExplorer/Assets/Island
```

Ouvrir ensuite `MystExplorer` dans Unity, lancer **Island > Build Scene**, ouvrir `Assets/Scenes/Island.unity`, puis **Play**.

## Commandes

| Touche | Action |
|---|---|
| ZQSD / WASD, souris | se déplacer, regarder |
| Maj | courir |
| Espace | sauter |
| E | ouvrir ou fermer une porte |
| F | voler à travers les murs |
| T | afficher ou masquer l'intérieur de la tour |
| R | revenir au départ |
| Échap | libérer la souris |

## Organisation

- `tools/export_gltf.py` : extraction vers glTF (décor, collisions, lumières, portes)
- `tools/check_*.py`, `tools/*Check.cs` : contrôles (trous, murs invisibles, trajets, seuils). Les `.cs` se copient dans `MystExplorer/Assets/Editor` le temps du test.
- `MystExplorer/` : projet Unity (construction de la scène, joueur, portes, zones, shaders)
