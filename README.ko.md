# Lilly Equipment Def Preset Creator

## 개요

RimWorld 1.7용 장비 Def 프리셋 제작기입니다. 기존 `Lilly-Apparel-Stat-Cloner`와 별개의 신규 모드이며, 기존 저장소와 저장 데이터를 수정하지 않습니다.

최초 지원 대상은 `ThingDef.IsApparel`로 판별되는 의류 장비와 `ThingDef.IsWeapon`으로 판별되는 무기입니다. 모자, 방어구, 방패 벨트 등 의류 Def는 의류 편집 경로를 사용합니다. 근접·원거리 무기 및 `IsWeapon`으로 판별되는 투척 장비는 무기 편집 경로를 사용합니다. 소비품, 재료, 건물, 식물, 동물 및 Pawn Def는 지원하지 않습니다.

## 사용 순서

1. Options → Mod Settings에서 `Lilly 장비 Def 프리셋 제작기`를 엽니다.
2. `프리셋 관리`에서 사용자 분류를 만들고 프리셋을 추가합니다.
3. 프리셋 편집 화면 상단의 `전체 장비 / 의류 / 무기` 라디오 버튼으로 적용 유형을 먼저 선택한 뒤, 프리셋 이름과 설명, 생성 DefName 접두사, 표시 이름 접미사 및 편집할 속성을 지정합니다.
4. `복제 작업`으로 이동해 프리셋을 선택합니다.
5. 검색 결과에서 호환되는 원본 장비를 여러 개 선택합니다.
6. 원본-프리셋 연결을 복제 대기 목록에 추가합니다.
7. 생성될 DefName을 검토하고 저장합니다.
8. 게임을 다시 시작하면 저장된 연결별로 복제 Def가 생성됩니다.

하나의 원본 장비에도 서로 다른 프리셋을 적용할 수 있습니다. 같은 원본에서 여러 변형을 생성하려면 각 프리셋의 DefName 접두사를 다르게 설정해야 합니다.

## 프리셋 관리

- 사용자가 분류를 추가하고 분류별 프리셋을 원하는 만큼 생성합니다.
- 프리셋은 독립 저장되며 한 프리셋의 변경이 다른 프리셋에 영향을 주지 않습니다.
- 기존 프리셋을 복제해 변형을 만들 수 있습니다.
- 유형은 의류, 무기, 전체 장비 중 선택합니다.
- 편집 화면에서는 적용 유형 라디오 버튼이 프리셋 이름 입력란보다 먼저 표시됩니다.
- 전체 장비 프리셋은 두 유형에 사용할 수 있고 전용 필드는 일치하는 유형에만 적용됩니다.

## 공통 설정

- DefName 접두사, Label 접미사, 설명
- 최대 중첩 수
- Stat Bases / Stat Factors / Stat Offsets
- `+ StatDef`를 누르면 StatCategoryDef별 카탈로그가 먼저 열리고, 분류를 고르면 해당 분류의 StatDef 목록에서 항목을 추가합니다. 이미 추가한 StatDef는 목록에서 제외됩니다.
- Trade Tags는 게임 내 장비 Def에 이미 등록된 태그를 검색하고 체크박스로 여러 개 선택합니다. 선택 목록은 전체 교체 옵션으로 적용합니다.

Stat Factor는 Harmony 패치로 착용 의류와 폰의 주 무기에 적용합니다. 음수 값 처리 여부는 해당 StatDef의 `applyFactorsIfNegative` 설정을 따릅니다.

## 의류 전용 설정

- Apparel Tags는 게임 내 의류 Def에 이미 등록된 태그를 검색하고 체크박스로 여러 개 선택해 교체
- Covered Body Parts는 등록된 BodyPartGroupDef 목록에서 검색·다중 체크해 교체
- Apparel Layers는 등록된 ApparelLayerDef 목록에서 검색·다중 체크할 수 있으며, 목록에 없는 항목은 `ApparelLayerDefName`을 직접 입력해 추가할 수도 있습니다.

목록 교체를 끄면 원본 목록을 상속하고, 켜면 체크한 항목만 프리셋 목록으로 대체합니다. 검색으로 항목을 좁힌 뒤 여러 개를 선택할 수 있으며, 선택하지 않은 항목은 해제됩니다. 기존 저장 데이터에만 남아 있는 태그도 목록에 표시됩니다. Apparel Layer는 직접 입력한 DefName도 저장하며, 실제로 해당 Def가 등록되어 있지 않으면 복제 시 적용 대상에서 제외됩니다.

## 무기 전용 설정

- 근접 Tool 공격력
- 근접 Tool 방어 관통
- 근접 Tool 재사용 대기
- 원거리 Verb 사거리
- 원거리 점사 횟수
- 원거리 준비 시간
- 원거리 재사용 대기

근접 Tool 설정은 복사된 무기의 모든 Tool에 적용합니다. 원거리 Verb 설정은 `VerbProperties.IsMeleeAttack`이 false인 항목에 적용합니다. 개별 Tool/Verb를 각각 편집하는 기능은 아직 없습니다.

## 복제 및 안전성

- 원본 ThingDef는 수정하지 않습니다.
- 원본 ThingDef, ApparelProperties, Tool, VerbProperties, recipeMaker 및 주요 가변 목록을 별도 복사한 뒤 오버라이드를 적용합니다.
- 생성 DefName은 ASCII 영문자, 숫자, 밑줄만 사용합니다.
- 이름이 충돌하면 기존 Def를 덮어쓰지 않고 로그를 남긴 뒤 건너뜁니다.
- 원본 Def 또는 StatDef를 찾을 수 없으면 해당 항목을 건너뜁니다.
- 복제 Def는 게임 로딩 완료 시점에 등록합니다. 저장된 원본-프리셋 연결은 다음 게임 시작 때 생성됩니다.
- 원본에 제작 레시피가 있는 경우 생성 장비의 implied recipe도 등록합니다.

## 최초 버전의 제한

최초 버전은 장비류 전용입니다. 소비품, 원자재, 건물, 가구, 식물, 동물, Pawn Def는 지원하지 않습니다.

모든 ThingDef 필드, 모든 Comps/ModExtensions 내부 구조, 개별 Tool/Verb의 전체 필드를 자동 편집하는 범용 리플렉션 편집기는 포함하지 않았습니다. 편집하지 않는 원본 속성은 가능한 범위에서 보존합니다.

## 의존성 및 빌드

- RimWorld 1.7
- Harmony 3.0
- .NET SDK 10

모드 루트의 `Build.bat`을 실행합니다. RimWorld 루트의 `Assembly-CSharp.dll`, `UnityStubs.dll`, Harmony 1.7 어셈블리가 필요합니다.
