# AI_WORK_GUIDE.md — Lilly Equipment Def Preset Creator

> 작업 시작 전 [RimWorldModBase README.MD](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)를 먼저 읽는다. 공통 빌드·경로·버전·CHANGELOG 규칙은 베이스 README가 기준이다.

## 프로젝트 개요

- 모드: Lilly Equipment Def Preset Creator
- 저장소 예정 이름: `Lilly-Equipment-Def-Preset-Creator`
- PackageId: `Lilly.EquipmentDefPresetCreator`
- Assembly: `Lilly.EquipmentDefPresetCreator.dll`
- 게임: RimWorld 1.7
- Harmony ID: `Lilly.EquipmentDefPresetCreator`
- 최초 지원: 장비류만. `ThingDef.IsApparel` 및 `ThingDef.IsWeapon`으로 분류한다.
- 제외: 소비품, 원자재, 건물, 가구, 식물, 동물, Pawn Def.
- 기존 `RimWorldLilly/Lilly-Apparel-Stat-Cloner` 저장소는 수정하지 않는다.

## 사용자 확정 설계

- 프리셋을 만든 뒤 각 프리셋의 `복제 대상 의류` 탭에서 원본 장비를 선택한다.
- 사용자 정의 분류 및 독립 프리셋을 지원한다.
- 하나의 프리셋을 여러 원본 장비에 재사용한다.
- 하나의 원본 장비에 서로 다른 프리셋을 적용할 수 있다.
- Options > Mod Settings에는 프리셋 편집 열기 버튼 하나를 둔다. 원본 장비 선택은 현재 프리셋 편집기의 복제 대상 의류 탭으로 이동하며 별도 CloneWork 화면이나 프리셋 선택 패널을 만들지 않는다.
- 복제 대상 의류 탭은 현재 프리셋에 호환되는 원본 장비를 표시하고 선택 목록을 해당 프리셋에 직접 저장한다. 별도 복제 대기 목록이나 ModSettings 기본 화면의 queue UI를 만들지 않는다. 복제 대상 탭의 `선택 저장` 및 편집기 하단의 `저장`은 프리셋 설정을 기록하며, 다음 게임 시작 때 각 프리셋의 SelectedSourceDefNames를 순회해 Def를 생성한다. 원본 장비 목록은 출처 모드별 접이식 그룹으로 묶고, 그룹 안에서는 이전 Apparel Stat Cloner와 같은 64×64 아이콘 타일을 사용한다. `ThingDef.uiIcon`을 `Widgets.DrawTextureFitted`로 표시하고, 툴팁에 Label·DefName·출처 모드·PackageId를 제공한다.
- 각 원본 장비 모드 그룹 헤더에 `모두 선택`/`선택 해제` 버튼을 둔다. 현재 검색 결과에서 해당 모드 그룹에 표시된 장비만 변경하며, 접힌 그룹에서도 버튼은 동작해야 한다.
- 복제 대상 탭의 원본 장비 목록 오른쪽에 필터 패널을 둔다. Covered Body Parts(BodyPartGroupDef), Apparel Tags, Trade Tags, Apparel Layers를 원본 의류 Def의 실제 값에서 동적으로 수집해 체크박스로 제공한다. 예를 들어 Royalty는 Apparel Tags 필터 항목으로 표시한다. 각 분류 안에서는 선택한 값 중 하나라도 일치하면 통과(OR), 여러 분류를 선택하면 각 분류 조건을 모두 만족해야 통과(AND)한다. 필터 전체 선택/해제 버튼은 필터 패널의 현재 검색 결과에 적용한다. 필터 상태는 복제 대상 의류 탭의 임시 UI 상태이며 프리셋에 저장하지 않는다.
- 원본 장비 목록의 스크롤 위치는 프리셋의 CategoryId를 키로 하는 메모리 딕셔너리에 보관한다. 프리셋 전환 직전에 이전 분류의 위치를 저장하고 다음 분류의 저장 위치를 복원한다. 동일 분류 내 프리셋은 같은 스크롤 위치를 공유한다.
- 프리셋 관리 화면은 별도 분류 패널을 제거하고, 좌측에 하나의 `분류 및 프리셋` 목록을 둔다. 분류는 접이식 그룹 헤더이며 프리셋은 각 분류 아래에 직접 나열한다. 검색은 모든 분류의 프리셋을 대상으로 하며 분류 추가·이름 변경·삭제를 유지한다.
- 프리셋 삭제와 저장 버튼은 탭 전환과 떨어진 편집 패널 하단 고정 푸터에 배치한다.
- 프리셋 편집기는 `기본 / 스탯 / ThingCategory / 거래 태그 / 제작 재료 / 제작 옵션 / 레시피 제작대 / 어필 태그 / 바디 파츠 / 어필 레이어 / 무기 / 복제 대상 의류` 상단 탭으로 설정을 분리한다. BodyPartGroupDef와 ApparelLayerDef, 레시피 제작대 설정은 각각 독립 탭에서 편집한다. 의류 전용 탭은 무기 전용 프리셋에서 숨기고, 무기 전용 탭은 의류 전용 프리셋에서 숨긴다. ThingCategory와 Trade Tags는 별도 탭으로 나눈다. 제작은 재료/옵션 탭으로 나누고 복제 대상은 현재 프리셋의 전용 탭에서 선택한다. 각 탭은 자체 Copy/Paste 및 이름 지정 Save/Load를 제공한다. 프리셋 Save/Delete 버튼은 탭 바에서 분리한 하단 푸터에 둔다. 탭마다 스크롤 위치와 콘텐츠 높이를 독립적으로 기억한다. 탭 바 전체는 어두운 프레임으로 감싸고 각 탭은 개별 배경·테두리를 가진다. 선택 탭은 글자 크기를 바꾸지 않고 청색 배경, 밝은 외곽선, 상단 강조선, 밝은 글자색으로 표시하고, 비선택/마우스 오버 상태도 서로 다른 배경과 글자색을 사용해 명확히 구분한다.
- 프리셋 편집 화면의 적용 장비 유형 라디오(전체 장비/의류/무기)는 프리셋 이름 입력란보다 위에 표시한다.
- 최초 개발 범위는 의류와 무기 등 장비류에 한정한다.
- 복제 Def는 Mod 생성자에서 `EquipmentDefPresetBootstrap.Schedule(this)`로 게임 로딩 완료 시점에 등록을 명시적으로 예약한다. 생성 예약/실행, 로드된 프리셋 수, 프리셋별 SelectedSourceDefNames 수, 장비 생성 및 레시피 처리 결과를 `[Lilly Equipment Def Preset Creator]` 로그로 남긴다. `[StaticConstructorOnStartup]`의 정적 초기화에만 의존하지 않는다. 각 프리셋의 SelectedSourceDefNames를 저장하면 다음 게임 시작 때 해당 목록에서 생성한다. 구버전의 CloneBindings는 최초 업그레이드 시 실제 대기 항목만 프리셋별 SelectedSourceDefNames로 이관하고 비운다.
- Mod Options 메인 화면에서 전체 설정 백업을 이름 있는 XML로 저장·불러오기한다. 저장 위치는 `Config/LillyEquipmentDefPresetCreator/`이며 Categories, Presets, CloneBindings 마이그레이션 플래그, SelectionListPresets, CommonStatPresets, OptionListPresets, PresetTabPresets를 포함한다. 불러오기는 현재 ModSettings 인스턴스에 설정 데이터를 교체하고 즉시 기본 설정 파일에도 저장한다.

## 주요 파일

| 경로 | 역할 |
|---|---|
| `Source/Mod.cs` | ModSettings 진입점, 프리셋 편집기 진입 버튼, Harmony 초기화. 별도 복제 대기 목록 UI는 두지 않는다. |
| `Source/Initialization/EquipmentDefPresetBootstrap.cs` | 저장된 연결을 로딩 완료 후 Def 생성기로 전달 |
| `Source/Settings/EquipmentDefPresetSettings.cs` | 분류, 프리셋, 원본-프리셋 연결, 공통 스탯·옵션 목록·탭 템플릿 라이브러리 저장 |
| `Source/Settings/EquipmentPresetModels.cs` | 프리셋·스탯 오버라이드·제작 재료·공통 스탯 및 탭 템플릿·복제 연결 데이터 |
| `Source/Generation/EquipmentDefGenerator.cs` | ThingDef 복사, 장비 유형별 오버라이드, shortHash 및 레시피 등록 |
| `Source/Defs/EquipmentStatFactorsExtension.cs` | Stat Factor 저장 |
| `Source/Patches/StatWorker_EquipmentFactorsPatch.cs` | 착용 의류와 주 무기의 Factor 적용 |
| `Source/UI/EquipmentDefCreatorWindow.cs` | 프리셋 관리/편집 화면. 복제 대상 의류 탭은 현재 프리셋에 맞는 원본 장비를 64×64 아이콘 타일로 선택해 프리셋에 직접 저장한다. |

## 장비 판별 규칙

- 의류: `ThingDef.IsApparel`
- 무기: `ThingDef.IsWeapon`
- 현재 모드에서 생성한 Def는 원본 검색에서 제외한다.
- `AnyEquipment`는 의류와 무기를 모두 허용한다.
- 방어구, 모자, 방패 벨트 등 ApparelProperties를 사용하는 장비는 의류 편집 경로를 사용한다.
- Weapon 편집기는 Tool 및 비근접 VerbProperties 오버라이드를 적용한다.

## 설정 적용 규칙

- 비활성 오버라이드는 원본 값을 유지한다.
- Stat Bases는 `ThingDef.statBases`, Stat Offsets는 `ThingDef.equippedStatOffsets`에 적용한다.
- `+ StatDef` 선택창은 StatDef를 `StatCategoryDef`별로 그룹화한 카탈로그로 표시한다. 카테고리를 선택하면 해당 분류의 스탯 목록을 열며, 이미 해당 프리셋 목록에 추가된 StatDef는 선택 항목에서 제외한다. 태그와 Def 목록 편집은 자유 입력 대신 검색 가능한 체크박스 다중 선택 UI를 사용한다.
- Stat Factors는 `EquipmentStatFactorsExtension`에 저장하고 Harmony postfix에서 착용 의류 및 주 무기에 적용한다.
- Trade Tags와 Apparel Tags는 좌우 분할 선택기를 사용한다. 왼쪽에 출처 모드 목록, 오른쪽에 선택한 모드에서 선언한 값을 표시한다. 같은 태그가 여러 모드에 선언되어 있으면 각 그룹에 보이지만 체크 상태는 공유한다.
- `DrawStringList`와 `DrawDefList`의 각 체크 목록에는 이름을 입력하는 저장/불러오기와 임시 복사/붙여넣기 도구 모음을 제공한다. 이름 붙인 목록은 ModSettings에 저장하고, 같은 ListType끼리만 불러오거나 붙여넣는다. ListType은 Tag/Def와 각 목록 라벨 조합으로 구분해 BodyPartGroupDef, Apparel Tags, 제작대 등 서로 다른 목록이 섞이지 않게 한다. 복사/붙여넣기는 현재 실행 중 UI의 임시 클립보드이며, 저장/불러오기는 게임 설정에 지속 보관한다.
- 공통 Stat Bases / Stat Factors / Stat Offsets는 현재 프리셋에서 임시 복사해 다른 프리셋에 붙여넣을 수 있다. 이름 있는 EquipmentCommonStatPreset 목록은 EquipmentDefPresetSettings.CommonStatPresets에 저장되며, 세 목록의 값과 Enabled 상태를 함께 보존한다. 각 StatDef 행 오른쪽의 `X`는 해당 StatDef의 Base / Factor / Offset 설정 항목만 모두 제거하며 게임의 StatDef 자체는 삭제하지 않는다. `ClearOriginalStats`가 켜져 있으면 복제 시 원본 ThingDef.statBases와 equippedStatOffsets를 먼저 비우고, 체크된 Stat Bases / Factors / Offsets만 다시 적용한다. 이 옵션은 프리셋 복사·붙여넣기·탭 템플릿·이름 있는 공통 스탯 템플릿에도 함께 저장한다. 기존 저장 데이터에서 해당 값이 없으면 false로 취급한다.
- BodyPartGroupDef와 ApparelLayerDef도 좌우 분할 선택기를 사용한다. 왼쪽은 출처 모드 목록이고 오른쪽은 선택한 모드의 Def 목록이다. 오른쪽 상단의 `모두 선택`/`해제`는 현재 선택 모드에만 적용하며, 목록 상단의 전체 선택/해제는 현재 검색 결과 전체에 적용한다. 저장된 미등록 값은 저장 전용 출처 그룹에 보존한다. 같은 이름의 태그는 기존 데이터 모델상 선택 상태를 공유한다.
- BodyPartGroupDef 자체에는 고정 부모/자식 목록이 없다. UI는 설치된 종족의 `race.body.AllParts`에서 해당 그룹이 적용된 `BodyPartRecord`를 찾고, 각 record의 `parent` 체인에 있는 상위 부위와 상위 record의 그룹을 집계한다. 확인되는 경우 항목 옆에 `상위 그룹` 및 `상위 부위`를 표시하고, 종족별 차이가 있을 수 있음을 툴팁에 명시한다.
- 태그·Def 목록의 각 항목 체크박스는 왼쪽, 이름은 오른쪽에 둔다. 적용 장비 유형 라디오도 표시 왼쪽·이름 오른쪽의 공통 UI 함수를 사용한다. ApparelLayerDef 직접 추가는 이미 DefDatabase에 등록된 실제 DefName만 허용하며, 새 ApparelLayerDef를 생성하는 기능이 아니다. UI 입력 시 GetNamedSilentFail로 존재 여부를 검증하고 미등록 이름은 거부한다. 이전 저장값 중 미등록 이름은 화면에 경고 표시하고 생성 로그에도 남긴다. Replace가 켜져 있어도 유효한 ApparelLayerDef가 하나도 확인되지 않으면 clone.apparel.layers를 빈 목록으로 덮지 않고 원본 레이어를 유지한다. 유효한 항목이 있으면 해당 항목만 적용하고 미등록 항목은 제외한다. 검색은 기존 선택을 지우지 않으며, Replace가 켜진 경우 유효한 선택 목록으로 교체한다.
- 프리셋별 제작/분류 오버라이드는 ThingCategoryDef 목록, 다중 제작 재료와 수량(costList), recipeMaker.workAmount, costStuffCount, stuffCategories, recipeMaker.recipeUsers 모드를 포함한다. 제작 재료 후보 UI는 왼쪽에 ThingCategoryDef parent/childCategories 계층, 오른쪽에 선택 분류의 childThingDefs를 표시한다. 레시피 제작대 설정은 별도 RecipeWorktables 탭으로 분리한다. 각 필드는 개별 상속/직접 설정 스위치를 가지며, 프리셋 복제 시 모든 값과 목록을 깊은 복사한다.
- 전용 제작대 Def는 `Defs/ThingDefs_Buildings/Lilly_EquipmentTable.xml`이며, `Patches/WorkGiverDef_EquipmentTable.xml`에서 `DoBillsMakeApparel`과 `DoBillsMakeWeapons`의 `fixedBillGiverDefs`에 등록한다. 이전 Lilly Apparel Stat Cloner의 1×1 table texture를 재사용한다.
- EquipmentDefPreset은 첫 초기화 때 `Lilly_EquipmentTable`이 존재하고 제작대 선택이 비어 있으면 RecipeUserMode.Add 및 전용 제작대를 기본 등록한다. `DedicatedEquipmentWorkTableDefaultInitialized` 플래그로 기존 사용자 선택을 덮어쓰지 않는다.
- CraftingMaterials, CraftingOptions, RecipeWorktables 탭은 해당 탭의 설정만 편집한다. 탭 템플릿은 PresetTabPresets에 TabType과 전체 프리셋 스냅샷으로 저장하며, 불러오기와 붙여넣기는 현재 탭 타입의 필드만 덮어쓴다. 다른 탭 타입 간 붙여넣기는 차단한다.
- 제작 재료 직접 설정이 켜지고 목록이 비어 있으면 비용 0으로 적용한다. 유효하지 않은 저장 재료만 존재하면 원본 비용을 보존하고 경고를 남긴다. RecipeUserMode.None은 clone의 recipeMaker를 null로 만들어 자동 레시피 생성을 막는다.
- 무기 Tool 수치는 복사된 모든 Tool에 적용한다.
- 원거리 Verb 수치는 `VerbProperties.IsMeleeAttack == false`인 복사본에 적용한다.
- 생성 DefName은 프리셋 접두사 + 원본 defName이다. ASCII 영문자, 숫자, 밑줄 외 문자를 제거한다.
- 충돌하는 DefName은 덮어쓰거나 숫자를 붙이지 않는다. 로그 후 건너뛴다.
- 원본 ThingDef, ApparelProperties, Tool, VerbProperties, recipeMaker 및 변경할 수 있는 목록을 독립 복사한다.
- ThingDef 복제 시 GraphicData 설정 객체는 별도 복사하되, 이미 로드된 Graphic 캐시는 원본과 공유한다. Graphic은 텍스처/마스크를 담는 공유 렌더 리소스이므로 동일한 설정을 가진 복제 장비마다 다시 만들지 않는다. shaderParameters·attachments·attachPoints·shadowData·damageData·asymmetricLink의 변경 가능한 데이터는 복제하고, attachments의 Graphic 캐시도 각 원본 첨부 그래픽과 공유한다. UI 아이콘 및 Stuff별 아이콘 텍스처/머티리얼도 원본의 로드된 캐시를 재사용한다. RimWorld 1.7의 ContentFinderRequester.requester는 ContentFinder의 모드별 탐색 우선순위를 고정하지 않고 오류 진단에만 쓰이므로, 복제 과정에서 같은 상대 경로를 재조회하지 않는다. 이 규칙은 다른 모드의 동명 텍스처/마스크가 잘못 선택되는 것을 막는다.
- RimWorld 1.7의 ThingDef 무기 Verb 목록은 공개 읽기 전용 `Verbs` getter와 private `verbs` backing field로 구성된다. C# 코드에서 `.verbs`를 직접 참조하지 않는다. 복제 시 backing field를 리플렉션으로 분리하고, Verb 설정 적용 시에는 `ThingDef.Verbs`로 순회한다.
- Options > Mod Settings의 모드 항목은 `About/About.xml`의 `<modIconPath>Lilly_64</modIconPath>`를 사용한다. 원본 아이콘 파일은 `Textures/Lilly_64.png`이며 RimWorld 1.7에서 이 아이콘이 모드 이름 왼쪽에 표시된다.
- 고유 shortHash를 지정하고 `DefDatabase<ThingDef>.InitializeShortHashDictionary()`를 갱신한다.
- 생성된 장비의 implied recipe는 `RecipeDefGenerator.ImpliedRecipeDefs()`와 `DefGenerator.AddImpliedDef<RecipeDef>`를 사용한다. 원본 장비의 `recipeMaker`가 null이어도 기존 `RecipeDef.products`에 원본 장비가 포함된 명시적 레시피를 복제할 수 있어야 한다. 이때 모든 결과물 중 원본 장비만 생성 장비로 바꾸고 재료·필터·작업 조건·연구 조건을 독립 복사한다. `RecipeUserMode`(KeepOriginal/Add/Replace/None)를 명시적 레시피에도 동일하게 적용하고, `None`에서는 복제 레시피를 만들지 않는다. 원본 `RecipeDef.AllRecipeUsers`를 사용해 직접 지정된 제작대도 보존한다. 명시적 RecipeDef의 Replace/Add 제작대는 원본 ThingDef의 recipeMaker 유무와 무관하게 프리셋에서 선택한 ThingDef를 `RecipeDef.recipeUsers`에 직접 설정한다. 원본 제작대가 없더라도 프리셋에서 제작대를 직접 지정할 수 있으며, recipeMaker가 없다는 사실만으로 경고하지 않는다. 결과물 RecipeDef를 찾지 못한 경우에만 원인 경고를 남긴다. 생성 후 고유 shortHash, DefDatabase 등록, ResolveReferences, 작업대 레시피 캐시 초기화를 수행한다. 원본 recipeMaker와 결과물 RecipeDef가 모두 없는 경우에도 RecipeUserMode.Add 또는 Replace이고 유효한 제작대가 선택되어 있으면 복제 장비의 costList·stuffCategories·costStuffCount·RecipeWorkAmount로 기본 RecipeMakerProperties를 구성한 뒤 RecipeDefGenerator.ImpliedRecipeDefs()로 Make_<복제DefName> RecipeDef를 생성한다. 기본 레시피는 Crafting 스킬 및 Crafting 작업 유형을 사용하고 선택 제작대를 직접 연결한다. KeepOriginal 또는 None이거나 유효한 제작대가 없으면 기본 레시피를 생성하지 않고 이유를 로그에 남긴다. OverrideCostStuffCount가 켜져 있고 값이 0이면 BuildableDef.MadeFromStuff가 false가 되도록 clone.stuffCategories도 빈 목록으로 바꿔 Stuff 재료 항목 자체를 제거한다.

- `Source/UI/EquipmentDefCreatorWindow.cs`의 `DrawStringList`/`DrawDefList`는 `ref string search`로 전달된 검색어를 LINQ 람다에서 직접 캡처하지 않는다. UI TextField 적용 후 지역 변수로 복사한 다음 일반 반복문에서 필터링한다. C# CS1628(ref/out/in 매개변수의 람다 캡처 제한)을 피하기 위한 규칙이다.
- 체크박스·라디오 버튼은 `DrawCheckboxWithLabel`/`DrawRadioButtonWithLabel`을 사용해 표시를 왼쪽, 이름을 오른쪽에 배치한다. 목록 항목은 기본 `Widgets.CheckboxLabeled`/`Widgets.RadioButtonLabeled`를 사용하지 않는다.
- `ModGroupedValue`로 태그와 Def의 출처 모드를 유지하고, `selectedModGroupByList`로 각 좌우 분할 목록의 현재 선택 모드를 관리한다. 좌측과 우측 스크롤 위치도 목록 종류별로 독립 보관한다. BodyPartGroupDef는 `BodyDef.AllParts`의 `BodyPartRecord.parent` 체인을 분석해 상위 그룹과 상위 부위를 툴팁에서 확인할 수 있게 한다.

## 알려진 제한

- 모든 ThingDef 필드를 자동 편집하는 범용 리플렉션 편집기는 아직 없다.
- 개별 Tool/Verb마다 따로 값을 지정하는 기능은 아직 없다.
- 모든 Comps 및 ModExtensions 내부 구조 편집은 아직 없다.
- Stat Factor는 착용 의류와 주 무기에 적용한다. 다른 장비 슬롯은 별도 검토 후 추가한다.
- 즉시 DefDatabase를 변경하지 않는다. 저장한 연결은 게임 재시작 후 생성한다.
- 로컬 빌드는 .NET SDK 10과 RimWorld 루트의 `Assembly-CSharp.dll`, `UnityStubs.dll`, Harmony 1.7 DLL이 필요하며 모드 루트의 `Build.bat`을 실행한다.
- `.github/workflows/build.yml`은 Windows GitHub Actions에서 .NET SDK 10을 설치하고 `RimWorldModBase/dll`의 1.7 참조 DLL을 내려받아 컴파일한다. main 브랜치 빌드 성공 시 생성된 `Assemblies/Lilly.EquipmentDefPresetCreator.dll`과 버전/CHANGELOG 갱신을 새 커밋으로 main에 푸시하고, 동일 파일을 Actions Artifact로도 업로드한다. Pull Request 빌드는 커밋하지 않는다.
- Actions 실행 결과를 확인하지 않고 빌드 성공을 주장하지 않는다.

## 완료 시 문서 갱신

기능 또는 구조가 바뀌면 이 문서와 한국어/영어 README를 함께 갱신한다. 공통 Build.bat, 경로, About 버전, CHANGELOG 및 누적 커밋 규칙은 베이스 README.MD를 따른다.

- ThingCategory 설정은 프리셋별 3가지 라디오 모드를 사용한다: 원본 목록 유지, 기존 체크 목록으로 교체, `Lilly_EquipmentPresetCategory` 자체 카테고리로 교체. 기존 저장 데이터의 `OverrideThingCategories` bool은 그대로 읽어 선택 목록 모드를 보존하고, 자체 카테고리 모드는 별도 `UseLillyEquipmentPresetCategory` 값으로 저장한다. 세 번째 모드는 생성 Def의 `thingCategories`를 `Lilly_EquipmentPresetCategory` 하나로 지정하며, 자체 ThingCategoryDef는 XML에서 Items 하위로 정의한다.
