# Third-party assets

All of these are licensed **CC0 1.0** (public domain). Attribution is not required; it is kept here for the record.

| Folder | Source | License |
|---|---|---|
| `PolyHaven/Models/*` | https://polyhaven.com (glTF 1k converted to FBX with Blender) | CC0 |
| `PolyHaven/Textures/*` | https://polyhaven.com (1k JPG PBR) | CC0 |
| `Characters/*` | Original cartoon characters (8 players, Cemal Dayı and Hanım): models, rigs, blend shapes and textures sculpted in code by `Tools/Blender/cizgi/`. No external packs. | CC0 |

The optional [MakeHuman / MPFB2](https://static.makehumancommunity.org) generation path uses the CC0 packs makehuman_system_assets, hats01, suits01, glasses01 and skins02. Build provenance is recorded in `Tools/Blender/out/<Name>.json`.

Poly Haven models: painted_wooden_chair_02, round_wooden_table_01, small_wooden_table_01, side_table_01, wall_clock, hanging_industrial_lamp, ceiling_fan, fancy_picture_frame_01, potted_plant_02, vintage_cabinet_01, brass_pot_01, cigarette_pack, wooden_stool_02.

Poly Haven textures: terracotta_floor_tiles, yellow_plaster, wood_plank_wall, walnut_veneer, velour_velvet, wood_table_worn.

## Mobil oyunlar (Assets/Resources/Mobil)

- Simgeler, arka planlar, telefon ve el çizimleri, yazılar, sesler ve ezgiler projenin kendi üretimidir (`Tools/Mobil`, Blender ve Python). Dışarıdan dosya kullanılmadı. **Project Original**

## Kendi mekânımız (Assets/Resources/Mekan)

- Dükkânda çalan ezgiler, gol sevinci ve duvara asılan tablolar projenin kendi üretimidir (`Tools/Mekan`, Python). Dışarıdan dosya kullanılmadı. **Project Original**

## Söz sesleri (Assets/Resources/Voices)

- 16 kahvehane sözü, 4 ses: [Piper](https://github.com/rhasspy/piper) TTS (GPL-3.0, yalnızca üretim aracı olarak kullanıldı, oyuna dahil değil) ve `tr_TR-dfki-medium` ses modeliyle üretildi; perde/hız değiştirilerek 4 karakter sesi elde edildi (`Tools/Voices/make_voices.py`).
- Ses modelinin verisi: DFKI Türkçe konuşma verisi (https://github.com/marytts/dfki-ot-data), lisans **CC BY-NC-SA 4.0**. Bu nedenle bu ses dosyaları **ticari olmayan** kullanım içindir ve aynı lisansla paylaşılır. Oyun ücretli dağıtılacaksa bu sesler değiştirilmelidir.
