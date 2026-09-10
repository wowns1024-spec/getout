# GetOut Lobby / Waiting Style Frame v1 — 생성 프롬프트

## 참조 이미지

1. 승인된 Main Menu Style Frame v1
   - `GetOut_MainMenu_StyleFrame_v1.png`
2. Figma `Lobby / Waiting` Wireframe
   - File key: `wVisIs5Xb5BGX0bP80dK7Z`
   - Node: `1:25`

## 프롬프트

Create a polished 16:9 game UI style frame for GetOut's “Lobby / Waiting” screen.

REFERENCE USE:
- Reference image 1 is the approved visual direction. Match its identity: warm sunset, stylized premium 3D, Ink Navy `#1B2230`, Warm Ivory `#F4EFE3`, Playful Yellow `#F1D66A`, bold condensed Korean display type, orderly UI with only small playful tape/hand-drawn accents.
- Reference image 2 is the existing 1920×1080 wireframe. Preserve its information architecture and approximate placement, but turn it into a production-quality presentation mockup.
- Do not copy unrelated placeholder styling from the wireframe.

GAME:
- Online first-person asymmetric party game, one homeowner versus four thieves.
- Lobby is also a safe practice yard where players can move, shoot, and place traps.
- Comic mischief, planned chaos, playful competition; never horror, military, sci-fi, childish toy UI, or casino UI.
- Target is Korean Windows PC players.

BACKGROUND:
- First-person 3D front yard of the same large suburban mansion at sunset, stylistically consistent with reference 1.
- The player is standing in the yard looking toward the house; include a small visible first-person toy-like improvised launcher at lower center/right.
- Show 4 other stylized player characters loosely practicing in the yard: one orange homeowner-coded figure and three teal thief-coded figures. Friendly slapstick silhouettes, no realistic weapons, no violence, no damage.
- Preserve a clear central gameplay view; UI must frame the scene rather than cover it.

LAYOUT — follow reference 2:
- Top-left compact room identity card with GETOUT, `앞마당 연습방`, `방장: Player1`.
- Top-center slim objective strip: `준비를 마치고 방장이 경기를 시작할 때까지 자유롭게 연습하세요.`
- Top-right compact room controls: `방 코드 A7K9Q`, a copy icon/button, settings gear icon, `로비 나가기`.
- Left upper-middle player list card titled `플레이어 5/5 · 희망 역할 · 준비 현황`.
- Five readable rows:
  - `Player1 | 집주인 | 대기 중`
  - `나 Player2 | 집주인 | 대기 중`
  - `Player3 | 도둑 | 준비 완료`
  - `Player4 | 도둑 | 대기 중`
  - `Player5 | 도둑 | 준비 완료`
- Use Homeowner Amber `#E89B3C` plus a house/key icon; Thief Teal `#36B7B0` plus a money-bag icon. Ready uses a check icon and text, not color alone. Mark the self row subtly.
- Under player rows, a small Warm Ivory warning strip with yellow accent: `집주인 희망자가 겹치면 경기 시작 시 무작위로 결정됩니다.`
- Right upper-middle compact practice-rules card with four concise icon-led bullets, not a wall of text.
- Bottom-left compact basic weapon HUD.
- Bottom-right compact trap inventory HUD with three trap items.
- Bottom-center action bar: current preferred role, `희망 역할 전환`, primary yellow `준비`, disabled dark `게임 시작`. Place a subtle `이동 · 사격 · 함정 설치 가능` status just above it.

VISUAL SYSTEM:
- Semi-opaque Ink Navy panels with 12–16 px corner radius, thin Warm Ivory borders or soft highlights, restrained soft shadow.
- Use modular cards with generous spacing. Reduce visual mass compared with the wireframe; avoid large opaque slabs.
- Warm Ivory for primary text. Secondary text in muted warm gray.
- Playful Yellow only for the current primary action, selection, or one tiny tape/arrow accent.
- Amber and Teal are semantic role accents only.
- No glassmorphism, neon glow, blueprint grids, torn-paper everywhere, excessive doodles, oversized cartoons, clutter, tiny unreadable text, UI covering the center, red danger palette, or purple sci-fi styling.
- Every Korean label should be legible and correctly spelled. Do not add extra English labels besides GETOUT and player names.
- This is a clean high-fidelity UI/UX validation frame, not concept art, not a cinematic poster, and not a wireframe.

## 생성 방식

- OpenAI 내장 ImageGen 사용
- 참조 이미지를 함께 전달한 guided generation
- 생성본은 톤앤매너 검증용이며 최종 Unity UI Asset이 아님
