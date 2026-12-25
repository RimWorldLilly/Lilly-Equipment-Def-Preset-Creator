[AI 작업 가이드](AI_WORK_GUIDE.md) | [공통 개발 지침](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)

[한국어](README.ko.md) | [English](README.en.md)

# Lilly Equipment Def Preset Creator

RimWorld 1.7용 장비 Def 프리셋 제작기입니다. 의류와 무기의 독립 프리셋을 관리하며, Base / Factor / Offset별로 원본 유지·값 지정·개별 제거를 설정할 수 있습니다. 커스텀 ApparelLayerDef를 생성해 여러 프리셋에서 공유하고, 비교할 장비 Def도 모드별 아이콘 선택 UI로 지정할 수 있습니다. 제작 재료·Apparel Tags 등은 좌우 분할 선택기로 편집합니다. 자체 ThingCategory 사용 시 의류는 `Apparel`, 무기는 `Weapons` 아래에 각각 분류됩니다.

GitHub Actions builds the mod on Windows with .NET SDK 10 and commits the successful build output to `Assemblies/Lilly.EquipmentDefPresetCreator.dll` on `main`.
