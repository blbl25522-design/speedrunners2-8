# SpeedRunners 2: King of Speed — 8 Players + Arabic

Two separate, independent mods for **SpeedRunners 2: King of Speed** (Steam, PC):

| Mod | What it does | Download |
|---|---|---|
| **SpeedRunners8** | 8 local players instead of 4 (players or CPUs): 8-slot character select, 8-card stage select, 8 runners in the race, one runner per player | `SpeedRunners8-v1.1.0.zip` (Releases) |
| **SpeedRunnersArabic** | Arabic translation of the menus, settings, tutorials, modes, items, titles and achievements | `SpeedRunnersArabic-v1.0.0.zip` (Releases) |

Install one or both, in any order. Both are BepInEx 5 plugins and share the same loader files.

---

## بالعربي

مودان منفصلان للعبة **SpeedRunners 2: King of Speed**:

- **SpeedRunners8**: يرفع عدد اللاعبين المحليين من 4 إلى 8 (لاعبون أو كمبيوتر).
  - شاشة اختيار الشخصيات فيها 8 خانات، وللاعبين 5 إلى 8 ألوان جديدة.
  - شاشة اختيار المرحلة فيها 8 بطاقات و8 مؤشرات.
  - السباق يتسع لـ 8 متسابقين، وأعلى الشاشة يعرض 8 بطاقات.
  - **لكل لاعب شخصية واحدة**: الشخصية التي يختارها لاعب تظهر عليها علامة قفل عند الباقين حتى يرجع صاحبها إلى قائمة الشخصيات أو يخرج. زر «عشوائي» يختار من الشخصيات الحرة فقط.
- **SpeedRunnersArabic**: تعريب القوائم والإعدادات والدروس التعليمية وأسماء الأطوار والأدوات والألقاب والإنجازات (1054 نصًا)، بخط Noto Sans Arabic وحروف متصلة من اليمين لليسار. حوارات القصة تبقى بالإنجليزية.

### التثبيت
1. أغلق اللعبة.
2. فك ضغط الملف وانسخ **كل محتوياته** إلى مجلد اللعبة (بجانب `SpeedRunners 2.exe`).
   المسار المعتاد: `C:\Program Files (x86)\Steam\steamapps\common\Speedrunners 2 King of Speed`
   (من Steam: كليك يمين على اللعبة ← إدارة ← تصفح الملفات المحلية).
3. شغّل اللعبة من Steam.

لتثبيت المودين معًا: انسخ الأول ثم الثاني، ووافق على استبدال الملفات المكررة (ملفات BepInEx نفسها في الاثنين).

### الإزالة
- لإزالة التعريب فقط: احذف المجلد `BepInEx\plugins\SpeedRunnersArabic`.
- لإزالة مود 8 لاعبين فقط: احذف المجلد `BepInEx\plugins\SpeedRunners8`.
- لإزالة كل شيء: احذف `winhttp.dll` و`doorstop_config.ini` و`.doorstop_version` ومجلد `BepInEx`.

### ملاحظات
- المود يعمل في «لعب محلي» فقط، واللعب أونلاين لم يُعدَّل.
- إضافة الكمبيوتر: تحرّك يمينًا من خانتك إلى خانة فارغة واضغط زر التأكيد.
- مجلد `BepInEx\unstripped_corlib` ضروري، لأن اللعبة مبنية بمكتبات .NET مقلّصة لا يعمل معها BepInEx. لا تحذفه.
- تعديل الترجمة: انسخ `ar.tsv.example` إلى `ar.tsv` في مجلد التعريب وعدّل النصوص (المفتاح ثم Tab ثم النص).

---

## English

### Install
1. Close the game.
2. Unzip and copy **everything** into the game folder (next to `SpeedRunners 2.exe`).
3. Start the game from Steam. To install both mods, copy one then the other and overwrite the shared files.

### Notes
- Local play only; online play is untouched.
- SpeedRunners8 keeps one runner per player: a runner picked by someone shows a lock for everyone else until its owner goes back to the runner list or leaves. "Random" only picks free runners.
- The game ships stripped .NET libraries, so the zips include a full Mono class-library set in `BepInEx/unstripped_corlib`
  (loaded through doorstop `dll_search_path_override`) and a BepInEx 5.4.23.2 with two small patches
  (`tools/bepfix/PatchBep.cs`: `Chainloader.IsHeadless` → false; `PatchPre.cs`: skip `Module.GetPEKind`).
- SpeedRunnersArabic replaces the English string tables at runtime from `ar.tsv` (embedded; a file next to the DLL overrides it).

### Build
Requires the .NET SDK and the game installed with the loader from a release zip:

```
dotnet build SpeedRunners8 -c Release -p:GamePath="<game folder>"
dotnet build SpeedRunnersArabic -c Release -p:GamePath="<game folder>"
```

Game assemblies are referenced from your own install (publicized at build time); none are included here.

### Credits
- [BepInEx](https://github.com/BepInEx/BepInEx) and [Harmony](https://github.com/pardeike/Harmony) (MIT).
- Mono class libraries (MIT) and Newtonsoft.Json (MIT) in `unstripped_corlib`.
- [Noto Sans Arabic](https://fonts.google.com/noto/specimen/Noto+Sans+Arabic) (SIL Open Font License).
- Made with the help of Claude (AI).

SpeedRunners 2: King of Speed belongs to its developers and tinyBuild. This is an unofficial fan mod.

License: MIT (mod source code).
