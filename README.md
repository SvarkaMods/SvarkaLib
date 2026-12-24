# SvarkaLib v3.4.1 (Core Framework, Performance & DevStudio)

**SvarkaLib** — это фундаментальная библиотека-фреймворк, оптимизатор памяти и внутриигровой конструктор модов для **RimWorld 1.7 (Waylith Engine / .NET 10)**.

SvarkaLib работает **без Harmony**: собственный SmartPatcher заменяет Harmony-патчи, а мододелы подписываются на игровые события атрибутом `[SvarkaHook]` одной строкой.

Мод решает две задачи одновременно: защищает FPS и стабильность в тяжёлых сборках для игроков, а также даёт мододелам готовые инструменты для создания оружия, брони, построек, событий, бункеров и C#-хуков без необходимости подключать `Harmony`.

**Совместимость:** RimWorld 1.7.5041+

---

## ⚡ Основные возможности

### 1. Ядро производительности и C#-хуки (`Core` & `Patching`)
* **`FastCache` и `TimedCache<TKey, TValue>`:** Потокобезопасный кэш рефлексии через компиляцию `Expression`-делегатов и игровой кэш с временем жизни в тиках — записи автоматически сбрасываются при смене сохранения, без утечек между мирами.

* **`TickScheduler` (Zero-Allocation):** Распределённый планировщик задач на базе хэша **FNV-1a** — равномерно размазывает нагрузку по разным тикам без выделения памяти в куче.
* **`SmartPatcher` и атрибуты `[SvarkaHook]`:** Позволяют подписывать C#-методы модов на игровые события (`Combat.Impact`, `World.Loaded`, `Map.Loaded`, `Game.Loaded`, `Game.Started`) одной строкой без подключения `0Harmony.dll`.
* **`CoreOptimizer` и `SafeLogger`:** Прогрев JIT при запуске, безопасное сжатие кучи LOH, изоляция исключений (`RunSafe`) и подавление спама одинаковых ошибок в логах (`WarnOnce` / `ErrorOnce`).

### 2. Готовые игровые механики без C# (`Content`)
* **Умные снаряды (`SvarkaBullet` + `SvarkaBulletExtension`):** Поджог (`igniteChance`), бонусный ЭМИ-урон (`empBonusDamage`), оглушение (`stunTicks`), взрыв в точке попадания (`explosiveRadius`), наложение любых болезней/эффектов (`applyHediff`) и вампиризм стрелка (`healShooterAmount`).
* **Умная броня и артефакты (`SmartArmorExtension` и `SmartItemExtension`):** Постепенное восстановление прочности, защита от токсичного газа (`blockToxicGas`), регенерация ран носителя (`healWearerPerInterval`), подпитка сытости/бодрости и пассивные баффы от предметов в инвентаре.
* **Умные постройки и животные (`SmartBuildingExtension` и `SmartPawnExtension`):** Автопочинка и тушение пожаров по всей площади здания (`OccupiedRect`), автозаправка топлива, генерация ресурсов с разбивкой по `stackLimit`, лечащие/баффающие ауры и регенерация животных/механоидов.
* **События, ASCII-бункеры и медицина:**
  * `SvarkaIncidentWorker` + `SvarkaIncidentExtension` — создание рейдов, сброса капсул и погодных событий в XML.
  * `SvarkaLayoutExtension` — генерация бункеров и комплексов прямо по ASCII-схеме в XML (`#` — стена, `D` — дверь, `L` — лут, `G` — охрана).
  * `IngestionOutcomeDoer_Svarka` — мгновенное заживление ран, снятие болезней и прокачка навыков при приёме препаратов.
  * `FactionInjectExtension` — автоматическая раздача оружия, брони и товаров фракциям и торговцам со сбросом кэшей генераторов игры.

### 3. Продвинутый XML, UI и терминал `DevStudio`
* **Безопасные XML-патчи:** `SvarkaPatchSet`, `SvarkaPatchMath`, `SvarkaPatchAddList`, `SvarkaPatchRemove`, `SvarkaPatchIfModLoaded`, `SvarkaPatchIfSetting` (условный патч по настройкам мода), `SvarkaPatchCopy`, `SvarkaPatchReplaceText` и `SvarkaPatchTexture`.
* **Автогенерация UI и патчноуты:** `AutoSettings` строит окно настроек по атрибутам `[SvarkaSetting]` (с прокруткой, процентами и временем), а `SvarkaChangelogManager` показывает игрокам красивое окно изменений при обновлении модов с файлом `SvarkaChangelog.xml`.
* **Встроенный терминал `Svarka DevStudio`:** Позволяет прямо в игре создать структуру нового мода (`newmod`), сгенерировать XML/C#-шаблоны (`add gun | armor | patch | incident | hook | comp | hediff`), проверить наличие PNG-текстур (`check textures`) и скомпилировать DLL (`build`).

---

## 📖 Примеры использования для мододелов

### Пример 1: Взрывная и оглушающая пуля (XML)
```xml
<ThingDef ParentName="BaseBullet">
  <defName>Bullet_SvarkaShock</defName>
  <label>шоковый заряд</label>
  <thingClass>SvarkaLib.Content.SvarkaBullet</thingClass>
  <graphicData>
    <texPath>Things/Projectile/Bullet_Small</texPath>
    <graphicClass>Graphic_Single</graphicClass>
  </graphicData>
  <projectile>
    <damageDef>Bullet</damageDef>
    <damageAmountBase>18</damageAmountBase>
    <speed>75</speed>
  </projectile>
  <modExtensions>
    <li Class="SvarkaLib.Content.SvarkaBulletExtension">
      <stunTicks>120</stunTicks>
      <empBonusDamage>10</empBonusDamage>
      <explosiveRadius>1.9</explosiveRadius>
    </li>
  </modExtensions>
</ThingDef>
```

### Пример 2: Событие со спавном ASCII-бункера (XML)
```xml
<IncidentDef>
  <defName>Svarka_AbandonedBunker</defName>
  <label>заброшенный бункер</label>
  <category>Misc</category>
  <targetTags><li>Map_PlayerHome</li></targetTags>
  <workerClass>SvarkaLib.Content.SvarkaIncidentWorker</workerClass>
  <baseChance>1.0</baseChance>
  <letterLabel>Обнаружен бункер</letterLabel>
  <letterText>Неподалёку обнаружен запечатанный бункер с припасами и охраной!</letterText>
  <letterDef>NeutralEvent</letterDef>
  <modExtensions>
    <li Class="SvarkaLib.Content.SvarkaLayoutExtension">
      <wallDef>Wall</wallDef>
      <stuffDef>Steel</stuffDef>
      <lootDef>ComponentIndustrial</lootDef>
      <lootCount>15</lootCount>
      <guardKind>Mercenary_Gunner</guardKind>
      <layout>
        <li>#######</li>
        <li>#..L..#</li>
        <li>#.G.G.#</li>
        <li>#..L..#</li>
        <li>###D###</li>
      </layout>
    </li>
  </modExtensions>
</IncidentDef>
```

### Пример 3: Подписка на события игры без Harmony (C#)
```csharp
using SvarkaLib.Patching;
using Verse;

namespace MyCustomMod
{
  public static class MyHooks
  {
      [SvarkaHook("Combat.Impact")]
      public static void OnHit(Thing shooter, Thing hitThing, IntVec3 pos, Map map)
      {
          if (hitThing is Pawn pawn)
              Log.Message($"[MyCustomMod] Попадание в {pawn.LabelShort}");
      }

      [SvarkaHook("Map.Loaded")]
      public static void OnMapReady(Map map)
      {
          Log.Message($"[MyCustomMod] Карта {map.Index} загружена!");
      }
  }
}
```


### Пример 4: Окно обновлений мода (`SvarkaChangelog.xml` в корне вашего мода)
```xml
<?xml version="1.0" encoding="utf-8"?>
<SvarkaChangelog>
  <version>1.2.0</version>
  <text>• Добавлено новое плазменное оружие и броня.
• Исправлен баланс рецептов на верстаке.</text>
</SvarkaChangelog>
```

---

## 📋 Порядок загрузки (Load Order)

1. SvarkaLib (Core Framework)
2. Core и официальные DLC
3. Моды от SvarkaMods и сторонние моды на базе SvarkaLib
4. Harmony — только если его требуют сторонние моды (тогда он ставится первым)

---

## 🛠️ Сборка из исходного кода
1. Поместите актуальные библиотеки движка (`Assembly-CSharp.dll`, `Waylith.dll`, `UnityEngine*.dll`) в папку `Source/Refs/`.
2. Запустите `Build.bat` (требуется **.NET 10 SDK**).
3. Готовый файл `SvarkaLib.dll` автоматически соберётся в `1.7/Assemblies/`.

## 📄 Лицензия
Проект распространяется под открытой лицензией **MIT** — вы можете свободно использовать `SvarkaLib.dll` как зависимость для своих модов.

 




🆕 Список изменений (v3.4.1)

•
Совместимость с многопоточным ядром SvarkaTurbo:
TimedCache<TKey, TValue> переведён на ConcurrentDictionary и
System.WeakReference против утечек памяти и гонок данных, а трекеры
пешек, брони и построек защищены от параллельного изменения 
коллекций и итерации по hediffs.


• Улучшенная защита от токсичного газа (blockToxicGas):
Броня теперь нейтрализует и накопительный ToxicBuildup, и мгновенный 
дебафф ToxGas даже после выхода пешки из облака газа.


• Точные таймеры производства ресурсов:
В SmartBuildingTracker и SmartPawnTracker циклы спавна переведены на потокобезопасные трекеры 
времени (ConcurrentDictionary), что исключает пропуски или дублирование при загрузке сохранений 
и малых интервалах.


• Защита XML-патчей и валидация конфигов: SvarkaPatchReplaceText защищён от 
случайного затирания вложенных дочерних тегов, SvarkaPatchIfSetting получил поддержку C#-свойств
(PropertyInfo), а в расширения добавлена проверка ошибок (ConfigErrors).
