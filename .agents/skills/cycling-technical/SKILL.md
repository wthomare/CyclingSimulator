---
name: cycling-technical
description: Développer les shaders de chaussée et les lots MultiMesh de CyclingSimulator.
---

# Matériaux et géométrie

Dans AtlasView, UV.x mesure la distance latérale signée, UV.y repart sur un multiple de 12 m et UV2.y suit la route entière. Choisir une période qui raccorde les tuiles. Filtrer les détails selon fwidth. Calculer le pire nombre d’instances avant de fixer la capacité. Examiner les coutures dans les virages et les reflets en marche arrière.

Consulter les [critères de rendu](../../../docs/CHAUSSEE.md) et documenter les essais sur la machine utilisée.
