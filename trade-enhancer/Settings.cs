using UnityEngine;

namespace TradeEnhancer
{
    // ===== 조정용 숫자 모음 =====
    // 여기 숫자만 바꾸고 게임을 끈 뒤 `dotnet build -c Release` 하면 반영된다.
    internal partial class ClientWindow
    {
        // ---- 윈도우 (레이어 1: img/window.png 배경) ----
        private const float Scale = 0.57f;        // 윈도우 크기 (원래 그림 대비)
        private const int PixelSize = 2;          // 픽셀아트 블록 크기 (2560x1440 화면 픽셀). 1 이면 필터 없음
        // 그림 위쪽 지지대 (0.10.27): 그림 1158 높이 중 위 184 픽셀이 지지대, 그 아래가 예전 그림(974)과 같은 틀
        private const float SupportPx = 184f, ImagePx = 1158f;
        private const float FrameTop = SupportPx / ImagePx;  // 틀 위쪽 (그림 높이 대비 비율)
        private const float FrameMargin = 30f;    // 다 내려왔을 때 틀 위쪽이 화면 위에서 떨어진 거리 (기준 픽셀, 예전 TopMargin)
        private const float TopMargin = FrameMargin - SupportPx * Scale; // 그림 맨 위 기준 (음수 = 지지대가 화면 위로 넘어감)
        private const float DownTime = 0.45f;     // 내려오는 시간 (초)
        private const float UpTime = 0.3f;        // 올라가는 시간 (초)
        private const float RefHeight = 1440f;    // 기준 화면 높이: 그림 픽셀 = 이 높이일 때 1:1 (바꾸지 말 것)

        // 윈도우 그림에서 회색 칸 위치 (그림 크기 대비 비율, 위가 0). 그림을 바꾸면 맞춰 줄 것
        private const float InnerLeft = 0.036f, InnerRight = 0.964f, InnerTop = 0.1925f, InnerBottom = 0.8780f; // 0.10.27: 지지대 그림 기준으로 다시 잼 (예전 0.040 / 0.855)

        // ---- 거래창 (레이어 2: 게임 거래창) 크기/위치 ----
        private const float TabletScale = 1.4f;   // 회색 칸 높이에 맞춘 크기에서 더 키우기 (글자/칸/버튼 전부)
        private const float InnerPad = 0.97f;     // 회색 칸에 맞출 때 여유
        private const float FitRefH = 818f;       // 배율 계산 기준 높이 (게임 원래 거래창 높이, 바꾸지 말 것)
        private const float TabletTopOffset = 20f; // 거래창 위쪽 = 윈도우 위쪽에서 이만큼 아래 (거래창 단위)

        // ---- 거래창 2단 배치 (거래창 안 좌표: 왼쪽 위 기준, x 오른쪽 / y 아래로 +) ----
        private const float TabletW = 920f, TabletH = 610f;   // 거래창 전체 (게임 원래 644 x 818)
        private const float LeftX = 24f, LeftW = 276f;        // 왼쪽 칸: 손님 이름 / 부제 / 관심사
        private const float RightX = 360f, RightW = 570f;     // 오른쪽 칸: 거래 목록 + 금액 줄
        private const float TopY = 40f;                       // 두 칸 위쪽
        private const float InfoY = 90f, InfoH = 40f;        // 관심사 줄: 왼쪽 칸 위에서 InfoY 아래, 높이 InfoH (너비는 LeftW, 내용은 넘쳐도 보임)
        private const float InfoLabelGap = 6f;                // "관심사" 글자와 태그 사이
        private const float InfoTagGap = 8f;                  // 태그 사이 (가로)
        private const float InfoLineGap = 6f;                 // 태그 줄 사이 (줄바꿈됐을 때)
        private const float InfoGroupGap = 14f;               // 묶음 사이 (제한 / 관심사)
        private const float ListH = 380f, FooterH = 70f;      // 목록 높이, 금액 줄 높이
        private const float ColumnH = ListH + FooterH + 30f;  // 칸 높이 (목록 + 구분선 여백 + 금액 줄)
        private const float ScrollbarGap = 6f;                // 목록 글자와 스크롤 막대 사이 (막대는 칸 오른쪽 끝에 붙음)
        private const float RowRightPad = 6f;                 // 목록 오른쪽 숫자(가격, 관심 없음)를 목록 오른쪽 끝에서 이만큼 안쪽으로
        private const float RowInset = 4f;                    // 목록 줄 폭 = 목록 너비 - 이만큼 (마우스 올렸을 때 상자 오른쪽 테두리 잘림 방지)
        private const float ButtonsW = 562f;                  // 버튼 줄 너비 (게임 원래 562 → 버튼은 그 안 가운데)
        private const float ButtonsY = TabletH - 80f;         // 버튼 줄 위치 = 거래창 바닥에서 80 위

        // ---- 흥정 버튼 (거래창 오른쪽 위) / 흥정 창 ----
        private const float BargainBtnW = 110f, BargainBtnH = 32f;  // 버튼 크기 (거래창 단위)
        private const float BargainBtnRight = 24f;                  // 거래창 오른쪽 끝에서 안쪽으로
        private const float BargainBtnY = 4f;                       // 거래창 위에서 아래로
        private const float BargainBtnFont = 20f;                   // 버튼 글자 크기
        private const float BargainPanelGap = 60f;                  // 흥정 창 = 거래창 오른쪽 + 이만큼 (윈도우 테두리 밖으로)
        private const float BargainPanelTop = 0f;                   // 흥정 창 위쪽 = 거래창 위쪽에서 이만큼 아래
        private static readonly Color BargainOpenTextColor = new Color32(0x10, 0x1c, 0x1c, 0xff); // 흥정 창 열렸을 때 버튼 글자 (바탕 민트)

        private const float StockPagesY = ButtonsY + 42f + 6f;     // 재고 페이지 선택기(< 재고 페이지 1/2 >) 위쪽 = 버튼 줄 바로 아래, 좌우 가운데

        private const float PageArrow = 28f, PageGap = 8f, PageLabelW = 64f; // 재고 페이지 [<] 1/5 [>]: 화살표 칸 크기, 칸과 숫자 사이, 숫자 칸 폭
        private const float PageFont = 20f;                         // 재고 페이지 글자 크기

        // ---- 거래창 글자 ----
        private const float NameTextScale = 1.35f;  // 손님 이름 글자 배율
        private const float TotalTextScale = 1.5f;  // 합계 금액 글자 배율
        private const float ListTextScale = 1.2f;   // 거래 목록 글자 배율 (물건 이름, 가격, 소제목)
        private const float InfoLabelScale = 1.3f;  // "관심사", "제한" 글자 배율
        private const float InfoTagScale = 1.3f;    // 태그(식품, 공구 등) 배율: 판/글자/아이콘 통째로

        // ---- 거래창 색 ----
        private static readonly Color Mint = new Color32(0x2b, 0xc4, 0xb0, 0xff);
        private static readonly Color SoftWhite = new Color32(0xe6, 0xe6, 0xe6, 0xff);
        private static readonly Color SubtitleColor = new Color(SoftWhite.r, SoftWhite.g, SoftWhite.b, 0.7f); // 부제(유인 요인 등)
        private static readonly Color BottomLineColor = new Color(Mint.r, Mint.g, Mint.b, 0f);                 // 목록과 금액 줄 사이 선
        private static readonly Color ScrollbarColor = new Color(Mint.r, Mint.g, Mint.b, 0.3f);                // 목록 스크롤 막대
        private static readonly Color SubHeaderPlateColor = new Color(Mint.r, Mint.g, Mint.b, 0.15f);          // 소제목 줄 판 (도매 할인 제안 등)
        private static readonly Color RowLineColor = new Color(1f, 1f, 1f, 0f);                                // 목록 줄 사이 선
        private static readonly Color OverBudgetColor = new Color32(0xe0, 0x4a, 0x3c, 0xff);                     // 합계가 손님 예산보다 클 때 합계 숫자
        private static readonly Color ButtonHoverColor = new Color(Mint.r, Mint.g, Mint.b, 0.18f);             // 버튼에 마우스 올렸을 때 바탕
        private static readonly Color ButtonBgColor = new Color(0f, 0f, 0f, 0.2f);                               // 버튼 평소 바탕 (검정 20%)

        // ---- 거래창 열 때 효과 (브라운관 켜지듯) ----
        private const float CrtTime = 0.35f;     // 효과 길이 (초). 0 이면 효과 없음
        private const float CrtStartAt = 0.8f;   // 윈도우가 이만큼(0~1) 내려왔을 때 시작
        private const float CrtSplit = 0.4f;     // 앞 40%: 빛줄이 좌우로 펴짐 / 뒤: 위아래로 펴지며 빛이 빠짐
        private const float CrtLineH = 0.012f;   // 빛줄 두께 (거래창 높이 대비)
        private static readonly Color CrtFlashColor = new Color(0.85f, 1f, 0.96f, 0.95f); // 빛 색

        // ---- 디버그 ----
        private static readonly bool DebugBorder = false; // true 면 빨간 테두리: 거래창 전체, 왼쪽 칸, 오른쪽 칸
    }
}
