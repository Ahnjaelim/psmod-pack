using UnityEngine;

namespace UiEnhancer
{
    // 재고 페이지 선택기 (게임 1.0.1.5 새 기능, "재고 페이지: 2/2" + < >): 게임은 관심사 줄(infoHost) 안에 만든다.
    // 우리 거래창에선 왼쪽 칸이 좁아 겹치므로 거래창 가운데 아래(버튼 줄 바로 위)로 옮긴다 (0.10.25).
    // 게임이 목록을 고칠 때마다 새로 만들므로 매 프레임 자리를 다시 잡는다.
    internal partial class ClientWindow
    {
        private void PlaceStockPages(RectTransform prt, NegotiationTabletFrame f)
        {
            if (f == null || f.infoHost == null) return;
            Transform sp = f.infoHost.Find("StockPages");
            var r = sp as RectTransform;
            if (r == null || !sp.gameObject.activeSelf) return;
            var tl = new Vector2(0f, 1f);
            if (r.pivot != tl) r.pivot = tl;
            float w = r.sizeDelta.x;
            Rect tr = prt.rect;
            var local = new Vector3(tr.xMin + (TabletW - w) * 0.5f, tr.yMax - StockPagesY, 0f);
            Vector3 want = prt.TransformPoint(local);
            if ((r.position - want).sqrMagnitude > 1e-6f) r.position = want;
        }
    }
}
