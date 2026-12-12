---
name: theomakhia-ui-system
description: 테오마키아(Theomakhía) 전용 Godot 4 UI/UX 디자인 시스템 및 'AI 슬롭' 방지 스킬입니다. 새로운 게임 화면, HUD, 내정/외교/전투 창, 모달, 카드, 버튼, 툴팁(.tscn 및 C# View)을 설계·생성·수정할 때 반드시 활성화하여 옵시디언-골드 디자인 토큰, 조선일보명조 단일 서체, 9-Slice TileFit, 하단 스크림 및 원형 메달 셰이더 규칙을 강제 적용합니다.
version: 1.0.0
---

# Theomakhía (테오마키아) UI/UX 디자인 시스템 & Anti-AI-Slop 규약

이 스킬은 오픈소스 디자인 스킬(`frontend-design`, `ui-ux-pro-max`)의 시각 위계·토큰·대비 원칙을 **Godot 4 (.NET) PC 전략 게임 환경**과 `theomakhia-art-style`(고대 그리스 신고전주의 유화 화풍)에 맞게 이식한 **공식 UI 설계 표준**입니다.

새로운 `.tscn` 씬이나 UI 컨트롤러(`.cs`)를 작성·리팩토링할 때는 본 문서의 금지 사항과 디자인 토큰을 예외 없이 준수해야 합니다.

---

## 1. AI 슬롭(AI Slop) & 올드한 UI 10대 절대 금지 규칙

1. ❌ **3중 액자 중첩("액자 속의 액자") 금지**
   - `temple_panel_frame.png` 같은 무거운 장식 텍스처 프레임은 화면 최외곽 루트(`MainFrame`) 1단계에만 사용합니다.
   - 내부 그리드·프리뷰·목록 서브 패널에 장식 액자를 중복 적용하지 말고, **반투명 다크 옵시디언 슬레이트(`StyleBoxFlat`) + 1px 금빛 헤어라인**으로 깔끔하게 계층을 분리합니다.
2. ❌ **9-Slice 무늬 고무줄 왜곡(`Stretch`) 금지**
   - 그리스 뇌문(Meander) 등 기하학 패턴이 있는 `StyleBoxTexture`에는 반드시 `axis_stretch_horizontal = 2` (`TileFit`), `axis_stretch_vertical = 2` (`TileFit`)를 지정하여 패널 비율이 달라져도 문양이 찌그러지지 않게 합니다.
3. ❌ **일러스트 전면 단색 암막(`Full-Rect Flat Dim`) 금지**
   - 원화 카드나 이벤트 삽화 전체에 60~70% 불투명 단색 `ColorRect`를 덮어 유화의 명암 대비를 죽이지 않습니다. 반드시 **하단 방향성 그라데이션 스크림 셰이더(`Shader_card_scrim`)**를 사용해 상단 65% 원화는 선명하게 노출하고 텍스트가 놓이는 하단만 어둡게 눌러줍니다.
4. ❌ **원화 정중앙 텍스트·대형 아이콘 침범 금지**
   - 카드(`CatalogCard` 등) 정중앙(인물 얼굴·신전 초점 위치)에 큰 아이콘과 제목을 배치하지 않고, **하단 배너 바(좌측 소형 원형 메달 배지 + 우측 좌정렬 타이틀)** 구조를 사용합니다.
5. ❌ **네모 스티커 아이콘 & 컬러 만화 이모지(`Segoe UI Emoji`) 절대 금지**
   - 사각형 연기/액자 배경이 포함된 아이콘 `TextureRect`에는 반드시 **원형 메달 마스킹 셰이더(`Shader_circular_medallion`)** 또는 투명 알파 컷아웃 PNG를 사용합니다.
   - 아이콘 미보유 폴백 심볼에 `Segoe UI Emoji` / `Noto Color Emoji` 등 3D 컬러 만화 이모지 폰트를 절대 연결하지 않으며, `Segoe UI Symbol` 등 **단색(Monochrome) 금빛 각인 심볼**만 허용합니다.
6. ❌ **AI식 특수문자 장식(`✦`, `◀`, `[ ]`) 및 공백 들여쓰기 금지**
   - `"✦ 제목 ✦"`, `"◀ 뒤로"`, `"[특성 요약]"`, `"  앞공백"` 같은 텍스트 하드코딩 장식을 금지합니다. 여백은 `MarginContainer`와 `StyleBox.content_margin_*`으로, 구분선은 `1px ColorRect` 헤어라인으로 처리합니다.
7. ❌ **일반 액션/랜덤/시작 버튼의 상시 선택 색상(`isSelected: true`) 고정 금지**
   - 현재 활성 상태를 나타내는 **탭·필터·옵션 토글**만 평상시 선택 색상(황금빛 앰버)을 유지합니다.
   - `창세 시작`, `랜덤`, `확인`, `닫기`, `메인 메뉴` 등 **클릭형 액션 버튼은 평상시 반드시 기본 다크 슬레이트 색상(`isSelected: false`)을 유지하고, 마우스 호버(Hover) 및 클릭(Pressed) 시에만 황금빛 선택 색상으로 점등**되게 합니다.
8. ❌ **버튼 크기 대비 왜소한 글자 크기 금지**
   - 버튼 높이에 비해 글자가 작아 보이지 않도록 아래 **2.1 서체 크기 스케일 규격**을 엄격히 준수합니다.
9. ❌ **다중 행 요약문·불릿 리스트 가운데 정렬 금지**
   - 설명 문단이나 `• 항목 : 값` 형태의 브리핑 리스트는 반드시 **좌측 정렬(`horizontal_alignment = 0`)**로 배치합니다.
10. ❌ **생성 이미지 우하단 AI 워터마크 방치 금지**
    - 외부 AI 생성 원화를 카드/배경 리소스로 변환할 때는 우하단 워터마크(`✦`)가 노출되지 않도록 비율 유지 인셋 크롭(예: 좌상단 2%, 우하단 7% 인셋)으로 깔끔히 제거합니다.

---

## 2. 공식 디자인 토큰 (Design Tokens)

### 2.1 타이포그래피 규격 (단일 서체 통일 원칙)
- **한국어 표준 서체**: `res://Assets/Fonts/ChosunMyeongjo.ttf` (`uid://c7telyl7fg0fp`)
  - 시작 화면(`MainMenu`), 세계 창조(`NewGameSetup`), 인게임 HUD 및 모달 전체에서 **조선일보명조 하나로 서체 톤을 완전 통일**합니다. (단, 한글 연속 타이핑 `LineEdit`에 한해 조합 중 자모 깨짐 방지용 폴백으로만 `NotoSerifKR-Bold` / `Pretendard-Medium`을 `Fallbacks` 배열에 추가합니다.)
- **영문 표준 서체**: `res://Assets/Fonts/Cinzel-Bold.ttf` (`uid://b0raq1u22p27t`) + `ChosunMyeongjo.ttf` 폴백
- **버튼·라벨 높이별 표준 `font_size`** *(반드시 `.tscn` 노드에 직접 지정하며 C# 런타임에서 덮어쓰지 않음)*:

| UI 요소 유형 | 권장 컨트롤 높이 | 표준 `font_size` | 비고 |
| :--- | :---: | :---: | :--- |
| 화면 메인 타이틀 / 메인 메뉴 항목 | - / `56px` | **`28px` ~ `32px`** | 아이보리 골드 + 하단 드롭 섀도 |
| 프리뷰 신격·종족명 / 모달 헤더 | - | **`24px` ~ `28px`** | 강조 골드(`#FAE699`) |
| 상단 메인 탭 / 하단 주요 액션 버튼 (`창세 시작`, `전부 랜덤`) | `48px` | **`20px` ~ `21px`** | `StyleBoxTexture` (`TileFit`) |
| 중형 보조/랜덤/옵션 선택 버튼 & `LineEdit` | `38px` ~ `44px` | **`19px` ~ `20px`** | 버튼 박스에 글자가 꽉 차도록 유지 |
| 소형 필터·정렬 필(Pill) 버튼 & 프리뷰 본문 설명 | `34px` ~ `36px` | **`18px`** | `ContentMarginTop/Bottom = 3` |
| 보조 상태·메타 라벨 (`해금됨`, `시작 권능`) | - | **`16px` ~ `17px`** | 상태별 시맨틱 컬러 적용 |

### 2.2 컬러 팔레트 토큰 (Obsidian & Antique Gold)

| 토큰 역할 | Godot `Color(R, G, B, A)` | 시각적 용도 |
| :--- | :--- | :--- |
| **심연 배경 (Backdrop)** | `Color(0.025, 0.035, 0.065, 1.0)` + 비네팅/그레인 셰이더 | 전체 화면 최하단 석판 배경 |
| **내부 그리드 패널 (Inner Slate)** | `Color(0.032, 0.042, 0.072, 0.72)` / 테두리 `Color(0.72, 0.60, 0.34, 0.28)` (`1px`, 반경 `8`) | 카드 그리드·목록 컨테이너 |
| **우측 프리뷰/상세 패널 (Inspector)** | `Color(0.042, 0.055, 0.092, 0.88)` / 상단 `2px`·나머지 `1px` 테두리 `Color(0.84, 0.70, 0.38, 0.48)` | 선택 항목 상세 정보창 |
| **필 버튼 기본 (Pill Idle)** | 배경 `Color(0.055, 0.070, 0.115, 0.82)` / 테두리 `Color(0.50, 0.44, 0.32, 0.38)` | 비선택 필터·보조 액션 버튼 평상시 |
| **필 버튼 호버 & 활성 (Pill Hover/Selected)** | 배경 `Color(0.170, 0.135, 0.075, 0.95)` / 테두리 `Color(0.95, 0.80, 0.42, 0.94)` + 글로우 `ShadowSize = 6` | 마우스 호버 시 및 활성 토글 상태 |
| **주 강조 텍스트 (Antique Gold)** | `Color(0.98, 0.90, 0.60, 1.0)` | 핵심 타이틀, 활성 버튼 텍스트 |
| **본문 가독 텍스트 (Marble Ivory)** | `Color(0.88, 0.90, 0.95, 1.0)` | 긴 설명문, 기본 버튼 텍스트 |
| **시맨틱 상태 (해금 / 미해금)** | 해금 `Color(0.58, 0.88, 0.64, 1.0)` / 미해금 `Color(0.95, 0.62, 0.52, 1.0)` | 조건 충족·경고 상태 표시 |

---

## 3. 표준 Godot 4 `CanvasItem` 셰이더 레퍼런스

### 3.1 카드 하단 방향성 그라데이션 스크림 (`Shader_card_scrim`)
카드 상단 일러스트는 투명하게 살리고 하단 타이틀 영역만 자연스럽게 눌러줍니다(`v_modulate`를 통해 `[Export] CardDimAlpha` 제어 연동).
```glsl
shader_type canvas_item;

varying vec4 v_modulate;

void vertex() {
	v_modulate = COLOR;
}

void fragment() {
	float bottom_grad = smoothstep(0.30, 0.84, UV.y);
	vec2 edge = abs(UV - vec2(0.5)) * 2.0;
	float vignette = smoothstep(0.68, 1.04, max(edge.x, edge.y)) * 0.18;
	float alpha = clamp(bottom_grad * v_modulate.a + vignette, 0.0, 0.94);

	float gold_line = exp(-pow((UV.y - 0.66) * 38.0, 2.0)) * clamp(1.0 - abs(UV.x - 0.5) * 1.5, 0.0, 1.0);
	vec3 rgb = mix(v_modulate.rgb, vec3(0.94, 0.78, 0.40), gold_line * 0.20 * v_modulate.a);

	COLOR = vec4(rgb, alpha);
}
```

### 3.2 사각형 아이콘 원형 메달 마스킹 (`Shader_circular_medallion`)
배경이 제거되지 않은 사각형 아이콘이나 외곽 액자가 그려진 아이콘을 중앙 부조만 크롭하여 매끄러운 원형 금빛 메달로 렌더링합니다.
```glsl
shader_type canvas_item;

uniform float crop_scale : hint_range(0.45, 1.0) = 0.68;
uniform float rim_strength : hint_range(0.0, 1.0) = 0.30;

varying vec4 v_modulate;

void vertex() {
	v_modulate = COLOR;
}

void fragment() {
	vec2 centered = UV - vec2(0.5);
	float dist = length(centered);
	float alpha_mask = 1.0 - smoothstep(0.455, 0.495, dist);
	vec2 sample_uv = clamp(vec2(0.5) + centered * crop_scale, vec2(0.0), vec2(1.0));
	vec4 tex = texture(TEXTURE, sample_uv);
	float rim = smoothstep(0.40, 0.47, dist) * alpha_mask * rim_strength;
	vec3 final_rgb = mix(tex.rgb, vec3(0.96, 0.82, 0.46), rim);
	COLOR = vec4(final_rgb, tex.a * alpha_mask) * v_modulate;
}
```

### 3.3 심연 석판 그레인 배경 (`Shader_setup_backdrop`)
단색 디지털 플라스틱 느낌을 없애는 방사형 비네팅 + 1.4% 미세 노이즈 배경입니다.
```glsl
shader_type canvas_item;

void fragment() {
	vec2 centered = (UV - vec2(0.5)) * vec2(1.15, 1.0);
	float radial = clamp(dot(centered, centered) * 1.45, 0.0, 1.0);
	vec3 center_col = vec3(0.042, 0.056, 0.096);
	vec3 edge_col = vec3(0.014, 0.020, 0.038);
	float grain = fract(sin(dot(FRAGCOORD.xy, vec2(12.9898, 78.233))) * 43758.5453);
	vec3 col = mix(center_col, edge_col, radial) + (grain - 0.5) * 0.014;
	COLOR = vec4(col, 1.0);
}
```

---

## 4. 신규 화면 제작 및 리디자인 워크플로우

1. **사전 씬 열람 (덮어쓰기 방지)**:
   - 수정 직전 반드시 디스크의 최신 `.tscn` 파일을 먼저 읽어 사용자가 Godot 에디터에서 조정한 위치·여백·크기 수치를 확인하고 100% 보존합니다.
   - 재사용 카드·탭·모달은 C# 동적 코드 생성 대신 독립 `.tscn` 서브 씬으로 분리하여 에디터 2D 뷰에서 마우스로 직접 편집 가능하게 유지합니다.
2. **레이아웃 및 토큰 매핑**:
   - 최외곽 프레임(`TileFit`) 1단 + 내부 옵시디언 슬레이트 패널(`StyleBoxFlat`) 2단 구조를 잡습니다.
   - 서체는 `ChosunMyeongjo.ttf`(영문 `Cinzel-Bold.ttf`)로 통일하고, 버튼 높이에 맞는 `font_size`를 `.tscn`에 지정합니다.
3. **상호작용 및 다국어 바인딩**:
   - 일반 액션 버튼은 기본 슬레이트 색상(`isSelected: false`) → 호버 시 황금빛 점등으로 연결하고, 카드 호버 시에는 레이아웃 크기 흔들림 없이 `SelfModulate` 명도 트윈(`0.95 → 1.08`)으로 생동감을 줍니다.
   - 모든 신규 UI 문구는 한국어(`ko`)와 자연스러운 신화 전략풍 영어(`en`) 1:1 쌍으로 로컬라이제이션 JSON에 동시 등록합니다.
4. **무결성 검증**:
   - 작업 완료 후 `dotnet build --nologo` 및 `dotnet test --nologo` 통과를 확인하고 `WorkLogs/YYYY-MM-DD/`에 기록합니다.

## 5. 기준 레퍼런스 파일
- 카드 프리팹 표준: `src/SeedOfDivinity.Game/CatalogCard.tscn`
- 화면 프레임 및 탭 조립 표준: `src/SeedOfDivinity.Game/NewGameSetup.tscn`, `src/SeedOfDivinity.Game/SetupTabDivinity.tscn`
- 버튼 기본/호버 스타일링 및 단색 심볼 폴백 표준: `src/SeedOfDivinity.Game/Scripts/NewGameSetupScreen.cs` (`StyleSetupButton`, `StyleFilterPillButton`, `BuildSetupIconFont`)
- 원화 화풍 규약 연계: `theomakhia-art-style` 스킬
