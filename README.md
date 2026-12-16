# ⚙️ SvarkaLib v3.0 — Core Framework для RimWorld 1.7

![RimWorld](https://shields.io)
![.NET](https://shields.io)
![License](https://shields.io)
![Author](https://shields.io)


**SvarkaLib** — высокопроизводительная библиотека-фреймворк, оптимизатор ядра и набор XML/C#-инструментов для создания модов **RimWorld 1.7** (движок **Waylith Engine** / **.NET 10**).

Разработана как лёгкая, автономная и отказоустойчивая база для проектов **SvarkaMods** и сторонних разработчиков. Полностью совместима с **Harmony** и **Combat Extended**.

---

## ⚡ Ключевые возможности

### 🚀 Производительность и оптимизация ядра
* **`FastCache` & `SmartPatcher`:** Потокобезопасный кэш типов, методов и полей с компиляцией Expression-делегатов (Zero-Allocation). Убирает тормоза стандартной рефлексии и не требует обязательной привязки к сторонним библиотекам.
* **`TickScheduler` & `SvarkaGameComponent`:** Распределённый планировщик периодических задач. Смещает фазы выполнения по детерминированному хэшу `FNV-1a` (задачи разных модов не бьют в один кадр) и выделяет **0 байт мусора** в ОЗУ.
* **`CoreOptimizer` & `SvarkaProfiler`:** Прогрев JIT-компиляции критичных методов при запуске игры, безопасная очистка оперативной памяти (`TrimMemorySafe` / сжатие LOH) и замер скорости функций в микросекундах.
* **`SafeLogger`:** Защищённый логгер с подавлением дубликатов (`WarnOnce` / `ErrorOnce`) и изоляцией сбоев отдельных модов (`RunSafe`).

### 🛠️ Инструменты для мододелов (XML и UI)
* **Условные XML-патчи без крашей:** `SvarkaPatchSet`, `SvarkaPatchMath` и `SvarkaPatchAddList` позволяют менять теги, умножать/прибавлять числа и добавлять элементы в списки. Если у игрока не установлен опциональный мод, патч тихо пропускается без красных ошибок.
* **Боевые и экономические расширения без C#:**
  * `SvarkaBullet` + `SvarkaBulletExtension` — поджог, ЭМИ-урон и лечение мелких ран стрелка при попадании.
  * `SmartArmorExtension` — пассивная регенерация прочности брони.
  * `FactionInjectExtension` — автоматическая интеграция нового оружия, брони и товаров в торговлю и фракции.
* **`AutoSettings`:** Автоматическая отрисовка галочек и ползунков в меню настроек мода по атрибуту `[SvarkaSetting]`.

---

## 📖 Примеры использования (XML)

### 1. Мягкие условные патчи (`Patches/*.xml`)

```xml
<!-- Замена или создание тега (не выдаёт ошибку, если мод не установлен) -->
<Operation Class="SvarkaLib.XmlExtensions.SvarkaPatchSet">
  <xpath>Defs/ThingDef[defName="Gun_Autopistol"]/statBases</xpath>
  <tag>MarketValue</tag>
  <value>350</value>
</Operation>

<!-- Математическое изменение баланса (add, multiply, set) -->
<Operation Class="SvarkaLib.XmlExtensions.SvarkaPatchMath">
  <xpath>Defs/ThingDef[defName="Gun_AssaultRifle"]/statBases/MarketValue</xpath>
  <operation>multiply</operation>
  <operand>1.25</operand>
</Operation>

<!-- Безопасное добавление элемента в список без дубликатов -->
<Operation Class="SvarkaLib.XmlExtensions.SvarkaPatchAddList">
  <xpath>Defs/ThingDef[defName="Gun_Autopistol"]/weaponTags</xpath>
  <itemValue>IndustrialGunAdvanced</itemValue>
</Operation>
```

### 2. Оружие, броня и фракции (`Defs/*.xml`)

```xml
<!-- Спецэффекты пули -->
<thingClass>SvarkaLib.Content.SvarkaBullet</thingClass>
<modExtensions>
  <li Class="SvarkaLib.Content.SvarkaBulletExtension">
    <igniteChance>0.25</igniteChance>
    <empBonusDamage>15</empBonusDamage>
    <healShooterAmount>3</healShooterAmount>
  </li>
</modExtensions>

<!-- Регенерация брони и раздача фракциям/торговцам -->
<modExtensions>
  <li Class="SvarkaLib.Content.SmartArmorExtension">
    <regenPerInterval>2</regenPerInterval>
  </li>
  <li Class="SvarkaLib.Content.FactionInjectExtension">
    <apparelTags><li>IndustrialMilitaryAdvanced</li></apparelTags>
    <tradeTags><li>Armor</li></tradeTags>
  </li>
</modExtensions>
```

---

## 📥 Установка для игроков

1. Скачайте свежий архив из раздела **[Releases](../../releases)**.
2. Распакуйте папку `SvarkaLib` в каталог `Mods/` вашей игры **RimWorld 1.7**.
3. Активируйте мод в меню игры согласно порядку загрузки ниже.

### 📋 Порядок загрузки (Load Order)
1. `Harmony` *(если установлена в сборке)*
2. `Core` и официальные DLC
3. **`SvarkaLib (Core Framework)`**
4. Моды от **SvarkaMods** и сторонние моды, требующие SvarkaLib

---

## 🔧 Сборка из исходников (.NET 10 SDK)

1. Скопируйте из папки установленного **RimWorld 1.7** файлы `Assembly-CSharp.dll`, `Waylith.dll` и `UnityStubs.dll` в папку `Source/Refs/`.
2. Запустите `Build.bat` (или выполните `dotnet build Source\SvarkaLib.csproj -c Release`).
3. Скомпилированная библиотека появится в `1.7/Assemblies/SvarkaLib.dll`.
