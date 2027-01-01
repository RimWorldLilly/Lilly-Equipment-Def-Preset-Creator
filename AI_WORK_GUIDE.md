# AI_WORK_GUIDE.md — Lilly Equipment Def Preset Creator

## UI 편의 규칙

- 가용 편집기 너비에서 한 줄 탭 너비가 96px 미만이면 상단 탭을 두 줄로 나누고, 넓은 화면에서는 한 줄을 유지한다. 탭 선택 시 글자 크기를 변경하지 않는다.
- 원본 장비 필터는 의류 전용 속성 필터다. `ThingDef.apparel == null`인 무기 등 비의류 항목은 필터 선택 상태와 무관하게 목록에 남겨야 한다.
- Stats 탭의 공통 스탯 Copy/Paste/Save/Load는 탭 상단 도구막대 하나로 제공한다. 공통 스탯 안에 별도 중복 도구 행을 만들지 않는다.
- 모든 탭 상단 도구막대의 조작 순서는 템플릿 이름 입력란 다음 `탭 저장 → 탭 불러오기 → 탭 복사 → 탭 붙여넣기`로 통일한다. 공통 스탯 탭도 같은 순서를 사용한다.
- 비교 Def 선택은 상단 헤더에서 열리는 별도 선택 패널로 제공한다. 복제 대상 탭과 동일한 좌측 출처 모드 목록 / 우측 64×64 아이콘 타일 구조, 검색 및 선택 해제를 사용하고 의류·무기를 모두 표시한다. 선택한 비교 Def는 편집기 임시 UI 상태이며 프리셋이나 모드 설정에 저장하지 않는다.
- 공통 스탯 표의 각 StatDef 행은 한 줄로 유지한다. Base / Factor / Offset 각각의 셀 안에 `원본 유지 / 값 지정 / 원본 제거` 라디오와 숫자 입력 영역을 좌우로 나란히 배치한다. 숫자 입력란은 모든 모드에서 항상 표시하고 입력 가능하게 유지하며, `값 지정`이 아닐 때는 어둡게 표시해 비활성 상태를 구분한다. 비활성 모드에서 입력한 숫자도 저장하고, 해당 모드에서는 복제 결과에 적용하지 않다가 `값 지정`으로 바꾸면 적용한다. 라디오 텍스트 라벨 너비는 각 라디오 영역의 남은 너비 중 2/3만 사용한다. Stat 항목명 열은 기존 너비의 절반으로 줄이고, 확보된 폭은 Base / Factor / Offset 열과 숫자 입력 영역에 배분한다. 행 끝 `X`는 해당 StatDef의 세 열 설정을 초기화하며, 개별 원본 제거와 혼동하지 않도록 한다.
- 기존 전체 원본 스탯 제거 옵션은 유지한다. 전체 제거가 켜지면 원본 Base / Factor / Offset을 제거한 뒤 `값 지정` 모드의 항목만 다시 적용한다. 전체 제거가 꺼져 있으면 세 열의 라디오 모드를 독립적으로 처리한다.
- 새 모드 값은 프리셋, 공통 스탯 템플릿, Stats 탭 템플릿 및 임시 복사 데이터에 모두 포함한다. 기존 저장 데이터의 `Enabled=true` StatDef 항목은 `SetValue`로 자동 변환하고, 그 외 항목은 기본 `KeepOriginal`으로 읽는다.
- 복제 대상 탭의 UI 명칭은 유형에 관계없이 `복제 대상`으로 통일한다.
- 프리셋 삭제는 대상 이름과 복제 대상 선택까지 함께 삭제됨을 알리는 확인 대화상자를 거친다.
- 프리셋 관리 화면의 검색 입력란 왼쪽에는 `검색 :` 라벨을 둔다.
- 새 분류 입력란은 분류 목록 위쪽의 `새 분류` 전용 행에 둔다. 각 분류 헤더 오른쪽에 `이름 변경`과 `삭제`를 표시하고, 이름 변경은 해당 행 안에서 편집·저장한다.
- 분류 삭제는 확인 대화상자를 거치며, 마지막 분류는 삭제할 수 없다. 삭제한 분류의 프리셋은 확인창에 표시된 대체 분류로 옮기고 프리셋 데이터와 복제 대상은 보존한다.
- 메인 프리셋 창의 최상단 헤더에는 프로젝트 제목을 왼쪽에 두고, 오른쪽에는 `비교 Def 선택` 버튼과 선택된 Def 라벨명을 먼저 배치한 뒤 기존 세 조작인 `소속 분류`, `프리셋 삭제`, `저장`을 같은 줄에 배치한다. 현재 프리셋 이름은 메인 헤더에 별도 표시하지 않는다. 세 조작은 편집기 하단 푸터에서 제거하며, 푸터를 제거한 높이는 편집 콘텐츠에 돌려준다.
- 비교 Def 선택은 현재 게임에 등록된 의류·무기 ThingDef를 대상으로 한다. 선택 상태는 편집 창의 임시 UI 상태이며 프리셋 설정에 저장하지 않는다. 선택된 Def의 표시 이름을 헤더에 보여주고 DefName과 출처 모드는 툴팁으로 제공한다.
- 어필 레이어 탭 상단에는 `DefName / 표시 이름 / 기본 우선순위(drawOrder)`를 입력해 실제 `ApparelLayerDef`를 생성하는 영역을 둔다. 커스텀 레이어 Def 정의는 모드 공용 설정과 전체 백업에 저장하고, 게임 시작 및 백업 불러오기 때 DefDatabase에 다시 등록한다. 같은 DefName이 이미 다른 모드 또는 Core에 있으면 기존 Def를 덮어쓰지 않고 생성을 거부한다. 커스텀 레이어는 현재 프리셋의 `ApparelLayerDefNames`에 자동 추가하고, 선택 여부와 우선순위 재정의는 프리셋별로 관리한다. 다른 프리셋에서 커스텀 레이어를 선택하면 해당 프리셋의 우선순위 항목도 기본 drawOrder로 자동 생성한다. 기존 레이어 목록은 검색·다중 선택 UI를 유지하며 기존 DefName 직접 입력 행은 제공하지 않는다. 기존 저장 데이터의 `ManualApparelLayerDrawOrderOverrides`는 호환을 위해 유지한다. 원본 ApparelLayerDef의 DefName/ID와 전역 drawOrder는 변경하지 않는다. 생성 의류의 마지막 레이어가 해당 레이어일 때만 프리셋 우선순위 확장을 적용하며, 이 기능은 `Apparel Layers 교체`가 켜져 있을 때 작동한다.
- 스탯 표는 각 Base / Factor / Offset 셀의 기존 숫자 입력 영역을 절반으로 나누어 왼쪽 절반은 항상 편집 가능한 프리셋 숫자 입력란, 오른쪽 절반은 선택된 비교 Def의 읽기 전용 원본값 표시 영역으로 사용한다. 비교 Def의 `statBases`, `EquipmentStatFactorsExtension.statFactors`, `equippedStatOffsets`에 해당 StatDef 값이 실제로 존재할 때만 비교값을 표시하고, 없으면 비교 영역을 비워 둔다. 비교값 조회는 원본 Def와 프리셋을 변경하지 않는다.


> 작업 시작 전 [RimWorldModBase README.MD](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)를 먼저 읽는다. 공통 빌드·경로·버전·CHANGELOG 규칙은 베이스 README가 기준이다.

## 누락된 원본 Def 및 의존 모드 처리 규칙

- `SelectedSourceDefNames`의 값은 Def가 현재 설치되어 있는지와 무관하게 저장한다. `EnsureDefaults`에서 미등록 DefName을 제거하거나 자동 정리하지 않는다.
- 원본 장비 Def가 없으면 해당 대상의 생성을 건너뛰되 프리셋과 선택 이름을 보존한다. 원본 Def 누락은 예상 가능한 의존 모드 비활성화 상태이므로 Log.Warning으로 출력하지 않는다.
- 초기 생성 및 실시간 적용에서 처리 보류된 원본 정보를 결과 목록으로 전달한다. 모드 옵션 메인에는 처리 보류 개수와 오른쪽의 상세 목록 버튼을 표시하고, 별도 창에서 원본 DefName·예상 복제 DefName·프리셋·보류 사유를 읽기 전용 텍스트로 보여준다. 전체 목록 복사 버튼으로 클립보드에 복사할 수 있어야 한다. 개수와 상세 목록은 같은 실행 결과를 사용하고, 설정에 저장하지 않고 초기 생성 또는 다음 실시간 적용 때 다시 계산한다.
- 처리 보류 개수는 선택 항목과 프리셋의 조합 단위로 센다. 같은 원본 Def가 서로 다른 프리셋에서 보류되면 각각 별도 항목이다.
- 원본 Def가 임시로 누락된 경우 이전에 등록된 생성 ThingDef/RecipeDef를 선택 해제로 오인해 비활성화하지 않는다. 실제 선택 해제 대상과 임시 누락 대상을 구분한다.
- 원본 모드가 다시 활성화되면 별도 재선택 없이 저장된 선택과 설정으로 재생성·갱신 가능해야 한다.
- `LoadSelectionForPreset`와 Clone Targets 템플릿 적용은 현재 DefDatabase에 없는 `SelectedSourceDefNames`를 필터링하거나 덮어쓰지 않는다. 선택 상태 컬렉션은 미등록 DefName도 문자열로 보존하며, 현재 확인 불가 항목은 UI에서 개수와 명시적 제거 동작을 제공한다.
- 사용자가 `보존 대상 제거`를 확인한 경우에만 현재 설치되지 않았거나 프리셋 유형과 맞지 않는 선택 이름을 삭제한다. 검색 선택 해제는 현재 보이는 결과에만 적용하고 숨겨진 보존 이름을 건드리지 않는다.
- StatDef, BodyPartGroupDef, ApparelLayerDef, ThingCategoryDef, StuffCategoryDef, 제작 재료 ThingDef, 작업대 ThingDef가 누락되어도 예외가 발생하지 않도록 `GetNamedSilentFail`로 확인한다. 적용할 수 없는 참조는 로그를 남기고 건너뛰며 설정 문자열을 삭제하지 않는다.
- 스탯 누락이 있는 동안 `ClearOriginalStats`를 무조건 실행하지 않는다. 누락된 스탯을 다시 적용할 수 있을 때까지 원본 Base / Offset을 유지한다. 유효한 개별 `RemoveOriginal` 및 `SetValue` 작업은 해당 StatDef에 한해 계속 적용한다.
- `EquipmentStatOverride.Mode`는 각 Base / Factor / Offset 항목의 `KeepOriginal / SetValue / RemoveOriginal`를 저장한다. 기존 `Enabled` 값은 저장 호환을 위해 유지하며, PostLoadInit에서 이전 `Enabled=true` 항목을 `SetValue`로 바꾼다. 생성기·카운터·UI는 `Enabled`가 아니라 `Mode`를 기준으로 동작한다.
- Factor의 `KeepOriginal`은 원본 장비에 이미 있는 `EquipmentStatFactorsExtension` 값을 보존한다. 개별 제거는 해당 StatDef만 삭제하고, 값 지정은 같은 StatDef의 기존 Factor를 교체한다. 전체 제거 옵션이 켜진 경우 기존 Factor도 초기화한 뒤 지정한 Factor만 다시 추가한다.
- 교체 모드의 ThingCategory/BodyPartGroup/작업대 항목이 모두 누락된 경우 원본 목록을 유지해 빈 목록으로 인한 잘못된 Def·레시피를 만들지 않는다. 의도적으로 저장된 빈 선택 목록은 기존 동작을 유지한다.
- 원본 장비 모드가 빠져 있으면 해당 원본에서 복제 Def를 새로 만들 수 없다. 세이브 내 기존 생성 장비의 Def 참조까지 보호하는 문제와 프리셋 설정 보존 문제를 혼동하지 말고, 세이브 안전성 한계를 문서에 명시한다.

## 초기 그래픽 및 아이콘 로딩 규칙

- RimWorld 1.7의 `ThingDef.PostLoad`는 GraphicData 그래픽 초기화를, `BuildableDef.PostLoad`는 UI 아이콘 초기화를 각각 `LongEventHandler.ExecuteWhenFinished` 콜백으로 예약한다.
- 게임 시작 시 복제 Def 생성기를 Mod 생성자에서 `ExecuteWhenFinished`에 직접 등록하지 않는다. 해당 콜백 목록은 등록 순서대로 실행되므로, 나중에 등록되는 바닐라 Def의 그래픽·아이콘 초기화보다 먼저 실행될 수 있다.
- Bootstrap은 `LongEventHandler.QueueLongEvent`로 별도 초기화 이벤트를 예약한다. 이 이벤트는 현재 로딩 이벤트의 전체 `ExecuteWhenFinished` 목록이 끝난 뒤 실행되어, 원본 ThingDef의 Graphic·마스크·UI/Stuff 아이콘 캐시가 준비된 상태에서 복제한다.
- 초기 복제와 실시간 적용 모두 메인 스레드에서 수행한다. GraphicDatabase, Material/Texture 및 DefDatabase 접근을 백그라운드 스레드로 옮기지 않는다.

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

## ThingCategoryDef 사용자 카테고리 정책

- `ThingCategory` 탭의 `UseLillyEquipmentPresetCategory` 옵션은 복제 원본의 유형에 맞는 전용 카테고리를 사용한다.
- 의류 카테고리 DefName은 기존 저장 필터와의 참조 호환성을 위해 `Lilly_EquipmentPresetCategory`로 유지하고, 부모를 `Apparel`로 지정한다.
- 무기 전용 `Lilly_EquipmentPresetWeaponCategory`는 `Weapons`를 부모로 지정한다.
- 전체 장비 프리셋에서도 생성 대상의 `ThingDef.IsApparel` / `ThingDef.IsWeapon`에 따라 자동으로 각각의 카테고리를 선택한다.
- 이 두 카테고리를 `Items` 아래에 직접 배치하거나, 의류와 무기를 하나의 공통 하위 카테고리에 넣지 않는다.

## 사용자 확정 설계

- 프리셋을 만든 뒤 각 프리셋의 `복제 대상` 탭에서 원본 장비를 선택한다.
- 사용자 정의 분류 및 독립 프리셋을 지원한다.
- 하나의 프리셋을 여러 원본 장비에 재사용한다.
- 하나의 원본 장비에 서로 다른 프리셋을 적용할 수 있다.
- Options > Mod Settings에는 프리셋 편집 열기 버튼 하나를 둔다. 원본 장비 선택은 현재 프리셋 편집기의 복제 대상 탭으로 이동하며 별도 CloneWork 화면이나 프리셋 선택 패널을 만들지 않는다.
- 복제 대상 탭은 현재 프리셋에 호환되는 원본 장비를 표시하고 선택 목록을 해당 프리셋에 직접 저장한다. 별도 복제 대기 목록이나 ModSettings 기본 화면의 queue UI를 만들지 않는다. 복제 대상 탭의 `선택 저장` 및 편집기 하단의 `저장`은 프리셋 설정을 기록한다. 게임 실행 중에는 모드 옵션의 `실시간 Def 적용`이 새 복제 Def 추가와 기존 복제 Def·레시피 갱신을 수행하며, 이미 등록된 복제 ThingDef의 완전 삭제만 게임 재시작으로 지연한다. 원본 장비 목록은 출처 모드별 접이식 그룹으로 묶고, 그룹 안에서는 이전 Apparel Stat Cloner와 같은 64×64 아이콘 타일을 사용한다. 아이콘은 `Widgets.ThingIcon(Rect, ThingDef, ...)`으로 렌더링하며 `ThingDef.uiIcon`을 `Widgets.DrawTextureFitted`로 직접 그리지 않는다. 기본 렌더러가 ThingDef의 아이콘 표시 속성을 처리하도록 복제 대상 목록과 비교 Def 선택창에서 동일한 방식을 사용한다. 툴팁에는 Label·DefName·출처 모드·PackageId를 제공한다.
- 각 원본 장비 모드 그룹 헤더에 `모두 선택`/`선택 해제` 버튼을 둔다. 현재 검색 결과에서 해당 모드 그룹에 표시된 장비만 변경하며, 접힌 그룹에서도 버튼은 동작해야 한다.
- 복제 대상 탭의 원본 장비 목록 오른쪽에 필터 패널을 둔다. Covered Body Parts(BodyPartGroupDef), Apparel Tags, Trade Tags, Apparel Layers를 원본 의류 Def의 실제 값에서 동적으로 수집해 체크박스로 제공한다. 예를 들어 Royalty는 Apparel Tags 필터 항목으로 표시한다. 각 분류 안에서는 선택한 값 중 하나라도 일치하면 통과(OR), 여러 분류를 선택하면 각 분류 조건을 모두 만족해야 통과(AND)한다. 필터 전체 선택/해제 버튼은 필터 패널의 현재 검색 결과에 적용한다. 필터 상태는 복제 대상 탭의 임시 UI 상태이며 프리셋에 저장하지 않는다.
- 원본 장비 목록의 스크롤 위치는 프리셋의 CategoryId를 키로 하는 메모리 딕셔너리에 보관한다. 프리셋 전환 직전에 이전 분류의 위치를 저장하고 다음 분류의 저장 위치를 복원한다. 동일 분류 내 프리셋은 같은 스크롤 위치를 공유한다.
- 프리셋 관리 화면은 별도 분류 패널을 제거하고, 좌측에 하나의 `분류 및 프리셋` 목록을 둔다. 분류는 접이식 그룹 헤더이며 프리셋은 각 분류 아래에 직접 나열한다. 검색은 모든 분류의 프리셋을 대상으로 하며 분류 추가·이름 변경·삭제를 유지한다.
- 프리셋 삭제와 저장 버튼은 탭 전환과 떨어진 편집 패널 하단 고정 푸터에 배치한다.
- 프리셋 편집기는 `기본 / 스탯 / ThingCategory / 거래 태그 / 제작 재료 / 제작 옵션 / 레시피 제작대 / 어필 태그 / 바디 파츠 / 어필 레이어 / 무기 / 복제 대상` 상단 탭으로 설정을 분리한다. BodyPartGroupDef와 ApparelLayerDef, 레시피 제작대 설정은 각각 독립 탭에서 편집한다. 의류 전용 탭은 무기 전용 프리셋에서 숨기고, 무기 전용 탭은 의류 전용 프리셋에서 숨긴다. ThingCategory와 Trade Tags는 별도 탭으로 나눈다. 제작은 재료/옵션 탭으로 나누고 복제 대상은 현재 프리셋의 전용 탭에서 선택한다. 각 탭 상단 도구막대는 탭 전체 설정의 Copy/Paste 및 이름 지정 Save/Load를 제공한다. 목록 선택기 내부의 별도 Copy/Paste/Save/Load는 개별 목록만 대상으로 하며 둘의 범위를 툴팁과 명칭으로 구분한다. Stats 탭은 공통 스탯 템플릿 기능을 동일한 상단 도구막대에 통합하고 별도 중복 행을 만들지 않는다. 프리셋 Save/Delete 버튼은 탭 바에서 분리한 하단 푸터에 둔다. 탭마다 스크롤 위치와 콘텐츠 높이를 독립적으로 기억한다. 탭 바 전체는 어두운 프레임으로 감싸고 각 탭은 개별 배경·테두리를 가진다. 선택 탭은 글자 크기를 바꾸지 않고 청색 배경, 밝은 외곽선, 상단 강조선, 밝은 글자색으로 표시하고, 비선택/마우스 오버 상태도 서로 다른 배경과 글자색을 사용해 명확히 구분한다.
- 프리셋 편집 화면의 적용 장비 유형 라디오(전체 장비/의류/무기)는 프리셋 이름 입력란보다 위에 표시한다.
- 최초 개발 범위는 의류와 무기 등 장비류에 한정한다.
- 복제 Def는 Mod 생성자에서 `EquipmentDefPresetBootstrap.Schedule(this)`로 게임 로딩 완료 시점에 등록을 명시적으로 예약한다. 생성 예약/실행, 로드된 프리셋 수, 프리셋별 SelectedSourceDefNames 수, 장비 생성 및 레시피 처리 결과를 `[Lilly Equipment Def Preset Creator]` 로그로 남긴다. `[StaticConstructorOnStartup]`의 정적 초기화에만 의존하지 않는다. 게임 시작 시 Bootstrap은 저장된 SelectedSourceDefNames를 사용해 초기 복제 Def를 등록한다. 게임 실행 중 프리셋 변경은 Mod Options의 `실시간 Def 적용`으로 새 ThingDef·RecipeDef를 추가하고 이 모드가 만든 기존 Def를 갱신한다. 선택 해제되거나 접두사 변경으로 남은 ThingDef 자체는 실행 중 제거하지 않으며 게임 재시작 후 저장된 선택 목록을 기준으로 정리한다. 구버전의 CloneBindings는 최초 업그레이드 시 실제 대기 항목만 프리셋별 SelectedSourceDefNames로 이관하고 비운다.
- Mod Options 메인 화면의 `실시간 Def 적용`은 `LongEventHandler.QueueLongEvent`를 통해 메인 스레드에서 실행한다. 현재 프리셋의 선택 장비를 대상으로 이 모드가 생성한 기존 ThingDef/RecipeDef는 동일 객체를 유지한 채 공개 필드를 갱신하고, 새 선택 항목은 DefDatabase에 추가한다. DefName·shortHash·index·modContentPack 같은 식별 필드는 갱신 대상에서 제외한다. 갱신 후 ThingCategoryDef, RecipeDef shortHash, ThingDef.AllRecipes 작업대 캐시, ApparelProperties/PawnApparelGenerator/StorageSettings 관련 캐시를 갱신한다. 이 모드가 생성한 오래된 RecipeDef는 DefDatabase에서 제거하지 않고 recipeUsers를 비워 모든 작업대에서 비활성화한다. 선택 해제·접두사 변경으로 남은 ThingDef 자체는 실행 중 제거하지 않으며, 재시작하면 저장된 선택 목록만으로 다시 생성되므로 완전 삭제는 다음 게임 시작 때 반영된다. 다른 모드 또는 XML에서 등록한 동일 DefName은 덮어쓰지 않는다.\nNaN

## 모드 변경으로 제거된 ApparelLayerDef 참조 방어

- 다른 모드 업데이트·비활성화·삭제 후에는 ThingDef의 `apparel.layers` 목록에 해석되지 않은 null 항목이 남을 수 있다. 저장된 Def 참조가 계속 유효하다고 가정하지 않는다.
- `PawnApparelTrackerSortLayerOrderPatch` Prefix는 바닐라 `SortWornApparelIntoDrawOrder`가 비교를 시작하기 전에 착용 의류의 `apparel.layers`에서 null 참조를 제거한다. null 목록은 빈 목록으로 초기화하고, 빈 목록의 LastLayer는 RimWorld 기본 Belt fallback을 사용한다.
- 착용 Apparel, ThingDef 또는 ApparelProperties가 누락되어 바닐라 비교자를 실행할 수 없으면 null-safe 정렬로 원본 메서드를 우회한다. Postfix도 `LastLayer`를 직접 역참조하지 않고 마지막 유효 레이어를 확인한다.
- 경고는 Def별로 중복을 제한한다. 생성 단계에서도 복제 원본의 BodyPartGroupDef/ApparelLayerDef 목록에 남은 null 항목을 제거하고, 우선순위 처리에서는 LastLayer를 직접 역참조하지 않는다. 삭제된 Def를 대체 Def로 재생성하거나 타 모드의 DefDatabase를 덮어쓰지 않는다. 이 처리는 현재 메모리의 잘못된 참조만 제거하며, 원본 모드가 돌아오면 다음 게임 시작에서 원래 참조가 다시 해석될 수 있다.
