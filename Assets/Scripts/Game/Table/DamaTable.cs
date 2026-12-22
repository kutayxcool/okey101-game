using System.Collections.Generic;
using UnityEngine;
using Okey.Core.Dama;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Kahvehane masası üzerinde 3B ahşap Türk Daması tahtası, açık/koyu ahşap taşlar,
    /// çift katlı altın halkalı Dama taşları, zorunlu yeme/hedef vurguları ve kayma/sıçrama animasyonları.
    /// </summary>
    internal sealed class DamaTable
    {
        public const float Felt = .7625f;
        const float BoardThick = .022f;
        const float SurfaceY = Felt + BoardThick;
        const float SqSize = .112f;
        const float PieceRadius = .041f;
        const float PieceH = .017f;

        readonly Transform root;
        readonly Transform[] seats;
        readonly int me;
        readonly AudioSource audio;
        readonly TileAudio tileAudio;

        static AudioClip tapClip, clackClip, promoteClip;
        static Material lightWood, darkWood, frameWood, brassMat, whitePieceMat, whiteRingMat, blackPieceMat, blackRingMat;
        static Material hlTargetMat, hlSelectedMat, hlMandatoryMat, hlLastMat, hlHoverMat;

        readonly Transform[] targetMarkers = new Transform[64];
        readonly Transform[] mandatoryMarkers = new Transform[64];
        readonly Transform[] lastMoveMarkers = new Transform[64];
        readonly Transform selectedMarker, hoverMarker;

        readonly DamaPieceAnim[] boardPieces = new DamaPieceAnim[64];
        readonly List<DamaPieceAnim> capturedWhite = new(); // Siyah'ın yediği beyaz taşlar
        readonly List<DamaPieceAnim> capturedBlack = new(); // Beyaz'ın yediği siyah taşlar

        DamaInfo info;
        int selectedSq = -1, hoveredSq = -1;
        readonly HashSet<int> legalTargets = new();
        readonly HashSet<int> movableSet = new();
        int prevMatchStage = -1;
        int prevMoveCount = -1;

        public int SelectedSquare => selectedSq;
        public int HoveredSquare => hoveredSq;

        public DamaTable(Transform room, Transform[] seats, int me, TileAudio tileAudio = null)
        {
            this.seats = seats;
            this.me = me;
            this.tileAudio = tileAudio;
            root = Root(room, "DamaTahtası");
            EnsureAssets();
            audio = root.gameObject.AddComponent<AudioSource>();
            audio.spatialBlend = .55f;
            audio.volume = .8f;

            BuildBoard();
            selectedMarker = BuildRing("SeçiliKare", hlSelectedMat, .048f, .0035f);
            hoverMarker = BuildRing("ÜzerindeKare", hlHoverMat, .046f, .0025f);
            for (int sq = 0; sq < 64; sq++)
            {
                var pos = SquareWorldLocal(sq);
                targetMarkers[sq] = BuildDiscMarker($"Hedef_{sq}", pos + Vector3.up * .0022f, hlTargetMat, .026f);
                mandatoryMarkers[sq] = BuildDiscMarker($"Zorunlu_{sq}", pos + Vector3.up * .0016f, hlMandatoryMat, .046f);
                lastMoveMarkers[sq] = BuildTileOverlay($"SonHamle_{sq}", pos + Vector3.up * .0009f, hlLastMat);
            }
        }

        public void SetVolumeScale(float scale)
        {
            if (audio) audio.volume = .8f * Mathf.Clamp01(scale);
        }

        public static Vector3 SquareWorldLocal(int sq)
        {
            int r = DamaGame.Row(sq), c = DamaGame.Col(sq);
            return new Vector3((c - 3.5f) * SqSize, SurfaceY, (r - 3.5f) * SqSize);
        }

        static void EnsureAssets()
        {
            if (lightWood) return;
            var lit = Bootstrap.Current.lit;
            var unlit = Bootstrap.Current.unlit;

            Material Lit(int hex, float smooth)
            {
                var m = new Material(lit);
                m.SetColor("_BaseColor", ColorHex(hex));
                m.SetFloat("_Smoothness", smooth);
                return m;
            }
            Material Glow(Color col)
            {
                var m = new Material(unlit);
                m.SetColor("_BaseColor", col);
                return m;
            }

            lightWood = Lit(0xE3CFA8, .28f);
            darkWood = Lit(0x764728, .32f);
            frameWood = Lit(0x472816, .38f);
            brassMat = Lit(0xE2B548, .76f);
            whitePieceMat = Lit(0xF1E6CE, .42f);
            whiteRingMat = Lit(0xCFB88E, .36f);
            blackPieceMat = Lit(0x241914, .46f);
            blackRingMat = Lit(0x4D392B, .40f);

            hlTargetMat = Glow(new Color(.24f, .88f, .48f, .92f));
            hlSelectedMat = Glow(new Color(.98f, .82f, .30f, .95f));
            hlMandatoryMat = Glow(new Color(.96f, .64f, .16f, .88f));
            hlLastMat = Glow(new Color(.95f, .84f, .44f, .35f));
            hlHoverMat = Glow(new Color(1f, .97f, .85f, .70f));

            tapClip = WoodTap("DamaDokunuş", .065f, 320f, 65f, .60f);
            clackClip = WoodTap("DamaYeme", .11f, 220f, 40f, .82f);
            promoteClip = PromoteChime("DamaTerfi");
        }

        static Color ColorHex(int hex) => new(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, 1f);

        static AudioClip WoodTap(string name, float dur, float freq, float decay, float gain)
        {
            int rate = 44100, n = Mathf.CeilToInt(rate * dur);
            var data = new float[n];
            var rnd = new System.Random(name.Length * 31);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Exp(-t * decay) * Mathf.Clamp01(t * 1400f);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t) * .55f + Mathf.Sin(2f * Mathf.PI * freq * 2.35f * t) * .25f;
                float click = ((float)(rnd.NextDouble() * 2 - 1)) * Mathf.Exp(-t * decay * 2.2f) * .45f;
                data[i] = (tone + click) * env * gain;
            }
            var c = AudioClip.Create(name, n, 1, rate, false);
            c.SetData(data, 0);
            return c;
        }

        static AudioClip PromoteChime(string name)
        {
            int rate = 44100, n = Mathf.CeilToInt(rate * .42f);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float f1 = t < .14f ? 523.25f : 783.99f;
                float env = Mathf.Exp(-t * 6.5f) * Mathf.Clamp01(t * 300f);
                data[i] = (Mathf.Sin(2f * Mathf.PI * f1 * t) * .5f + Mathf.Sin(2f * Mathf.PI * f1 * 1.5f * t) * .25f) * env * .55f;
            }
            var c = AudioClip.Create(name, n, 1, rate, false);
            c.SetData(data, 0);
            return c;
        }

        void BuildBoard()
        {
            float grid = SqSize * 8f;
            float outer = grid + .088f;
            // Ana ahşap gövde ve çerçeve.
            Block(root, new Vector3(0f, Felt + BoardThick * .46f, 0f), new Vector3(outer, BoardThick * .92f, outer), frameWood, 0x472816);
            // Köşe pirinç süsleri.
            float corner = outer * .5f - .016f;
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    Block(root, new Vector3(sx * corner, SurfaceY - .0004f, sz * corner), new Vector3(.026f, .003f, .026f), brassMat, 0xE2B548);

            // 64 ahşap kare + tıklanabilir hedef (Hit.spot = Spot.DamaSquare).
            for (int sq = 0; sq < 64; sq++)
            {
                int r = DamaGame.Row(sq), c = DamaGame.Col(sq);
                bool dark = ((r + c) & 1) == 0;
                var pos = SquareWorldLocal(sq);
                var tile = Block(root, new Vector3(pos.x, SurfaceY - .002f, pos.z),
                    new Vector3(SqSize - .0016f, .004f, SqSize - .0016f), dark ? darkWood : lightWood, dark ? 0x764728 : 0xE3CFA8);
                tile.name = "Kare_" + DamaGame.SquareName(sq);
                var col = tile.gameObject.AddComponent<BoxCollider>();
                col.size = new Vector3(1f, 12f, 1f);
                col.center = new Vector3(0f, 5f, 0f);
                var hit = tile.gameObject.AddComponent<Hit>();
                hit.spot = Spot.DamaSquare;
                hit.index = sq;
            }
        }

        Transform BuildRing(string name, Material mat, float radius, float yOff)
        {
            var t = Disc(root, Vector3.up * (SurfaceY + yOff), radius * 2f, .0022f, 0xffffff, true);
            t.name = name;
            t.GetComponent<Renderer>().sharedMaterial = mat;
            t.gameObject.SetActive(false);
            return t;
        }

        Transform BuildDiscMarker(string name, Vector3 pos, Material mat, float radius)
        {
            var t = Disc(root, pos, radius * 2f, .0022f, 0xffffff, true);
            t.name = name;
            t.GetComponent<Renderer>().sharedMaterial = mat;
            t.gameObject.SetActive(false);
            return t;
        }

        Transform BuildTileOverlay(string name, Vector3 pos, Material mat)
        {
            var t = Box(root, pos, new Vector3(SqSize * .92f, .0012f, SqSize * .92f), 0xffffff, true);
            t.name = name;
            t.GetComponent<Renderer>().sharedMaterial = mat;
            t.gameObject.SetActive(false);
            return t;
        }

        DamaPieceAnim CreatePiece(DamaPiece piece, Vector3 pos)
        {
            bool white = piece > 0;
            bool dama = DamaGame.IsDama(piece);
            var go = Root(root, white ? "BeyazTaş" : "SiyahTaş", pos);
            var mainMat = white ? whitePieceMat : blackPieceMat;
            var rimMat = white ? whiteRingMat : blackRingMat;

            var bottom = Disc(go, new Vector3(0, PieceH * .5f, 0), PieceRadius * 2f, PieceH, white ? 0xF1E6CE : 0x241914);
            bottom.GetComponent<Renderer>().sharedMaterial = mainMat;
            var inner = Disc(go, new Vector3(0, PieceH + .0006f, 0), PieceRadius * 1.48f, .0016f, white ? 0xCFB88E : 0x4D392B);
            inner.GetComponent<Renderer>().sharedMaterial = rimMat;

            // Terfi edince görünür olacak çift katlı Dama tacı + altın pirinç halka.
            var crown = Root(go, "DamaTacı");
            var topDisc = Disc(crown, new Vector3(0, PieceH * 1.48f, 0), PieceRadius * 1.84f, PieceH * .92f, white ? 0xF1E6CE : 0x241914);
            topDisc.GetComponent<Renderer>().sharedMaterial = mainMat;
            var goldRing = Disc(crown, new Vector3(0, PieceH * 1.98f, 0), PieceRadius * 1.38f, .0032f, 0xE2B548);
            goldRing.GetComponent<Renderer>().sharedMaterial = brassMat;
            var gem = Disc(crown, new Vector3(0, PieceH * 2.08f, 0), PieceRadius * .62f, .0038f, white ? 0xF1E6CE : 0x241914);
            gem.GetComponent<Renderer>().sharedMaterial = mainMat;
            crown.gameObject.SetActive(dama);

            var anim = go.gameObject.AddComponent<DamaPieceAnim>();
            anim.Init(piece, crown, pos);
            return anim;
        }

        Vector3 CapturedTrayPos(bool whitePiece, int index)
        {
            // Yenen beyaz taşlar Siyah'ın sağında (+X), yenen siyah taşlar Beyaz'ın sağında (-X) dizilir.
            float sideX = whitePiece ? .56f : -.56f;
            int col = index / 8;
            int row = index % 8;
            float x = sideX + (whitePiece ? col * .09f : -col * .09f);
            float z = (row - 3.5f) * .092f;
            return new Vector3(x, Felt + .001f, z);
        }

        public void Hover(int sq) => hoveredSq = sq;

        public void Select(int sq)
        {
            selectedSq = sq;
            RebuildLegalTargets();
            UpdateHighlights();
        }

        public bool IsLegalTarget(int sq) => legalTargets.Contains(sq);
        public bool IsMovable(int sq) => movableSet.Contains(sq);

        void RebuildLegalTargets()
        {
            legalTargets.Clear();
            if (info?.legalMoves == null || selectedSq < 0) return;
            for (int i = 0; i < info.legalMoves.Length; i++)
            {
                int packed = info.legalMoves[i];
                if (packed / 64 == selectedSq) legalTargets.Add(packed % 64);
            }
        }

        public void Refresh(Snapshot v)
        {
            var prev = info;
            info = v.dama;
            if (info?.board == null || info.board.Length != 64) return;

            bool freshMatch = prev == null || (prevMatchStage != 0 && info.stage == 0) || info.moveCount < prevMoveCount;
            prevMatchStage = info.stage;
            prevMoveCount = info.moveCount;

            if (freshMatch)
            {
                ClearAllPieces();
                for (int sq = 0; sq < 64; sq++)
                {
                    var p = (DamaPiece)info.board[sq];
                    if (p != DamaPiece.Empty)
                        boardPieces[sq] = CreatePiece(p, SquareWorldLocal(sq));
                }
            }
            else
            {
                SyncBoardDelta();
            }

            // Yasal hamle / zorunlu yeme kümelerini güncelle.
            movableSet.Clear();
            if (info.movable != null)
                for (int i = 0; i < info.movable.Length; i++) movableSet.Add(info.movable[i]);

            bool myTurn = info.stage == 0 && info.SeatOf(info.turnSide) == me;
            if (!myTurn) selectedSq = -1;
            else if (info.chainSquare >= 0) selectedSq = info.chainSquare;
            else if (selectedSq >= 0 && !movableSet.Contains(selectedSq)) selectedSq = -1;

            RebuildLegalTargets();
            UpdateHighlights();
        }

        void SyncBoardDelta()
        {
            // 1) Önce son hamlede hareket eden taşı doğrudan kaydır / sıçrat (animasyon korunsun).
            int lf = info.lastFrom, lt = info.lastTo, lc = info.lastCaptured;
            if ((uint)lf < 64 && (uint)lt < 64 && lf != lt && boardPieces[lf] != null)
            {
                var moved = boardPieces[lf];
                var targetPiece = (DamaPiece)info.board[lt];
                if (targetPiece != DamaPiece.Empty && DamaGame.Owner(moved.Piece) == DamaGame.Owner(targetPiece))
                {
                    boardPieces[lf] = null;
                    if (boardPieces[lt] != null)
                    {
                        Object.Destroy(boardPieces[lt].gameObject);
                        boardPieces[lt] = null;
                    }
                    boardPieces[lt] = moved;
                    bool isJump = lc >= 0;
                    moved.MoveTo(SquareWorldLocal(lt), isJump ? .28f : .22f, isJump ? .078f : .012f);
                    bool promoted = !DamaGame.IsDama(moved.Piece) && DamaGame.IsDama(targetPiece);
                    if (promoted) moved.Promote(targetPiece);
                }
            }

            // 2) Yenen taşı tahtadan kaldırıp kenardaki toplanan taş sırasına kaydır.
            if ((uint)lc < 64 && boardPieces[lc] != null && info.board[lc] == 0)
            {
                var cap = boardPieces[lc];
                boardPieces[lc] = null;
                bool whiteCap = cap.Piece > 0;
                var tray = whiteCap ? capturedWhite : capturedBlack;
                var trayPos = CapturedTrayPos(whiteCap, tray.Count);
                tray.Add(cap);
                cap.MoveTo(trayPos, .36f, .105f);
            }

            // 3) Kalan tüm kareleri kesin sunucu durumuyla eşitle (yeniden bağlanma vb. için tam güvenlik).
            for (int sq = 0; sq < 64; sq++)
            {
                var want = (DamaPiece)info.board[sq];
                var cur = boardPieces[sq];
                if (want == DamaPiece.Empty)
                {
                    if (cur != null)
                    {
                        Object.Destroy(cur.gameObject);
                        boardPieces[sq] = null;
                    }
                }
                else if (cur == null || DamaGame.Owner(cur.Piece) != DamaGame.Owner(want))
                {
                    if (cur != null) Object.Destroy(cur.gameObject);
                    boardPieces[sq] = CreatePiece(want, SquareWorldLocal(sq));
                }
                else if (cur.Piece != want)
                {
                    cur.Promote(want);
                }
            }
        }

        void UpdateHighlights()
        {
            bool myTurn = info != null && info.stage == 0 && info.SeatOf(info.turnSide) == me;
            bool showMandatory = myTurn && info.mandatoryCapture;

            if (selectedMarker)
            {
                bool on = myTurn && (uint)selectedSq < 64;
                selectedMarker.gameObject.SetActive(on);
                if (on) selectedMarker.localPosition = SquareWorldLocal(selectedSq) + Vector3.up * .0028f;
            }

            for (int sq = 0; sq < 64; sq++)
            {
                bool isTarget = myTurn && legalTargets.Contains(sq);
                targetMarkers[sq].gameObject.SetActive(isTarget);

                bool isMand = showMandatory && movableSet.Contains(sq) && sq != selectedSq;
                mandatoryMarkers[sq].gameObject.SetActive(isMand);

                bool isLast = info != null && (sq == info.lastFrom || sq == info.lastTo);
                lastMoveMarkers[sq].gameObject.SetActive(isLast && !isTarget);
            }
        }

        public void Cue(int seat, int code, string message)
        {
            if (!audio) return;
            if (code == DamaHost.CueMove)
            {
                var clip = tileAudio?.PickClip(Okey.Core.EventKind.MoveRack) ?? tapClip;
                audio.pitch = Random.Range(.94f, 1.07f);
                audio.PlayOneShot(clip ? clip : tapClip, .75f);
            }
            else if (code == DamaHost.CueCapture)
            {
                var clip = tileAudio?.PickClip(Okey.Core.EventKind.Discard) ?? clackClip;
                audio.pitch = Random.Range(.92f, 1.04f);
                audio.PlayOneShot(clip ? clip : clackClip, .92f);
            }
            else if (code == DamaHost.CuePromote && promoteClip)
            {
                audio.pitch = 1f;
                audio.PlayOneShot(promoteClip, .95f);
            }
        }

        public void Tick(float dt)
        {
            float pulse = 1f + .10f * Mathf.Sin(Time.time * 5.2f);
            if (info != null && info.stage == 0 && info.SeatOf(info.turnSide) == me)
            {
                foreach (int sq in legalTargets)
                    if ((uint)sq < 64 && targetMarkers[sq])
                        targetMarkers[sq].localScale = new Vector3(.052f * pulse, .0022f, .052f * pulse);
                if (info.mandatoryCapture)
                {
                    float mPulse = 1f + .06f * Mathf.Sin(Time.time * 4.4f);
                    foreach (int sq in movableSet)
                        if ((uint)sq < 64 && sq != selectedSq && mandatoryMarkers[sq])
                            mandatoryMarkers[sq].localScale = new Vector3(.092f * mPulse, .0022f, .092f * mPulse);
                }
            }
            if (hoverMarker)
            {
                bool showHover = info != null && info.stage == 0 && (uint)hoveredSq < 64 && hoveredSq != selectedSq;
                hoverMarker.gameObject.SetActive(showHover);
                if (showHover) hoverMarker.localPosition = SquareWorldLocal(hoveredSq) + Vector3.up * .0025f;
            }
        }

        void ClearAllPieces()
        {
            for (int i = 0; i < 64; i++)
            {
                if (boardPieces[i]) Object.Destroy(boardPieces[i].gameObject);
                boardPieces[i] = null;
            }
            for (int i = 0; i < capturedWhite.Count; i++) if (capturedWhite[i]) Object.Destroy(capturedWhite[i].gameObject);
            capturedWhite.Clear();
            for (int i = 0; i < capturedBlack.Count; i++) if (capturedBlack[i]) Object.Destroy(capturedBlack[i].gameObject);
            capturedBlack.Clear();
        }

        public void Dispose()
        {
            ClearAllPieces();
            if (root) Object.Destroy(root.gameObject);
        }
    }

    // Dama taşının kayma, sıçrama ve terfi zıplama animasyonu.
    internal sealed class DamaPieceAnim : MonoBehaviour
    {
        public DamaPiece Piece { get; private set; }
        Transform crown;
        Vector3 startPos, targetPos;
        float startTime, duration, arcHeight;
        bool moving;

        public void Init(DamaPiece piece, Transform crownObj, Vector3 pos)
        {
            Piece = piece;
            crown = crownObj;
            startPos = targetPos = pos;
            transform.localPosition = pos;
        }

        public void MoveTo(Vector3 to, float dur, float arc)
        {
            startPos = transform.localPosition;
            targetPos = to;
            startTime = Time.time;
            duration = Mathf.Max(.08f, dur);
            arcHeight = arc;
            moving = true;
        }

        public void Promote(DamaPiece promoted)
        {
            Piece = promoted;
            if (crown) crown.gameObject.SetActive(DamaGame.IsDama(promoted));
            // Kısa bir sevinç zıplaması.
            if (!moving) MoveTo(targetPos, .28f, .055f);
        }

        void Update()
        {
            if (!moving) return;
            float u = Mathf.Clamp01((Time.time - startTime) / duration);
            float ease = u * u * (3f - 2f * u);
            var p = Vector3.Lerp(startPos, targetPos, ease);
            p.y += Mathf.Sin(u * Mathf.PI) * arcHeight;
            transform.localPosition = p;
            if (u >= 1f)
            {
                moving = false;
                transform.localPosition = targetPos;
            }
        }
    }
}
