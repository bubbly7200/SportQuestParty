// =====================================================================
//  SportQuest Party – Play page client
//  Screens: 1) Lobby Plaza (avatars walk around)  2) Finger Soccer  3) Result
//  The server (GameHub + SoccerEngine) is the referee: it simulates every
//  shot and sends the frames; this file only draws them and sends input.
// =====================================================================
(function () {
    "use strict";

    const cfg = window.SQ_CONFIG;
    const W = 360, H = 560, FX0 = 20, FX1 = 340, FY0 = 40, FY1 = 520, M0 = 135, M1 = 225;
    const DISC_R = 16, BALL_R = 10, BALL = 10, POWER = 0.13, MAX_PULL = 123;
    const RED = "#E8735A", BLUE = "#5B8DEF";
    const PITCH = "#E8F0EA", LINE = "#D3E2D7";

    // ---------------------------------------------------------------- DOM
    const $ = id => document.getElementById(id);
    const screens = { lobby: $("lobbyScreen"), game: $("gameScreen"), result: $("resultScreen") };
    const canvas = $("pitch"), ctx = canvas.getContext("2d");
    const plaza = $("plaza"), readyBtn = $("readyBtn"), banner = $("turnBanner");

    const dpr = Math.min(window.devicePixelRatio || 1, 3);
    canvas.width = W * dpr;
    canvas.height = H * dpr;

    // ---------------------------------------------------------------- state
    let snap = null;              // last snapshot from the server
    let myTeam = null;            // "A", "B" or null (spectator)
    let isLocal = cfg.local;
    let pos = null;               // positions currently drawn [x0,y0,...]
    let animating = false, waitingForShot = false;
    let drag = null, pointer = null;
    let clockLeft = null, clockTimer = null, timeUpSent = false;
    let showingResult = false;
    let shotsTaken = 0;           // first shot shows the hand hint
    let queue = Promise.resolve();
    const enqueue = fn => (queue = queue.then(fn).catch(err => console.error(err)));

    const flipped = () => !isLocal && myTeam === "B";
    const teamName = t => (t === "A" ? "Red" : t === "B" ? "Blue" : "-");
    const playerOf = t => snap?.players.find(p => p.team === t);
    const me = () => snap?.players.find(p => p.username === cfg.me);
    const canShoot = () => snap && snap.state === "Aiming" && !animating && !waitingForShot &&
        (isLocal ? myTeam != null : myTeam === snap.turn);
    const discRange = t => (t === "A" ? [0, 4] : [5, 9]);

    function show(name) {
        for (const [k, el] of Object.entries(screens)) el.classList.toggle("d-none", k !== name);
        closeEmoteMenu();
    }

    // ---------------------------------------------------------------- SignalR
    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/game")
        .withAutomaticReconnect()
        .build();

    connection.on("Joined", d => { myTeam = d.myTeam; isLocal = d.isLocal; });
    connection.on("State", s => enqueue(() => apply(s)));
    connection.on("Moved", m => movePlazaAvatar(m.username, m.x, m.y));
    connection.on("MatchStarted", s => enqueue(async () => {
        showingResult = false;
        timeUpSent = false;
        apply(s);
        show("game");
        await flash("Kick off!");
    }));
    connection.on("ShotPlayed", shot => enqueue(async () => {
        waitingForShot = false;
        await play(shot.frames);
        if (shot.goalBy) await flash(goalText(shot.goalBy));
        apply(shot.state);
    }));
    connection.on("MatchFinished", d => enqueue(() => { apply(d.state); showResult(d.summary, false); }));
    connection.on("MatchAbandoned", d => enqueue(() => { apply(d.state); showResult(d.summary, true); }));
    connection.on("Emote", e => showEmote(e));
    connection.onreconnecting(() => msg("Reconnecting…"));
    connection.onreconnected(() => { msg(""); join(); });
    connection.onclose(() => msg("Disconnected – refresh the page"));

    async function join() {
        try {
            await connection.invoke("JoinRoom", cfg.code, cfg.local);
        } catch (err) {
            msg(cleanError(err));
        }
    }

    async function start() {
        try {
            await connection.start();
            await join();
        } catch (err) {
            msg("Could not connect to the game server. " + cleanError(err));
        }
    }

    function cleanError(err) {
        const m = (err && err.message) || String(err);
        const i = m.indexOf("HubException:");
        return i >= 0 ? m.substring(i + 13).trim() : m;
    }

    // ---------------------------------------------------------------- apply server state
    function apply(s) {
        snap = s;
        if (!animating) pos = Float32Array.from(s.bodies);
        isLocal = s.isLocal;
        const m = me();
        myTeam = m ? m.team : null;

        // which screen?
        if (s.state === "Lobby") {
            if (!showingResult) show("lobby");
        } else if (!showingResult) {
            show("game");
        }

        renderLobby();
        renderGameHeader();
        setClock(s.state === "Lobby" ? null : s.secondsLeft);
    }

    // ---------------------------------------------------------------- LOBBY
    function avatarHtml(p, size) {
        const color = p ? p.bodyColor : "#B4B2A9";
        const face = p ? p.face : "?";
        const hat = p && p.hat ? `<span class="sq-hat" style="font-size:${size * 0.5}px">${p.hat}</span>` : "";
        return `<span class="sq-avatar" style="width:${size}px;height:${size}px;background:${esc(color)};font-size:${size * 0.5}px">${hat}<span>${face}</span></span>`;
    }

    function renderLobby() {
        const s = snap;
        // seats
        const seat = t => {
            const p = playerOf(t);
            if (!p && isLocal && t === "B")
                return `<div class="seat B"><span class="bar"></span>${avatarHtml({ bodyColor: BLUE, face: "🙂" }, 34)}<div class="who">Guest</div><span class="state">same device</span></div>`;
            if (!p)
                return `<div class="seat ${t}"><span class="bar"></span>${avatarHtml(null, 34)}<div class="who text-muted">${teamName(t)} seat</div><span class="state">waiting</span></div>`;
            const st = s.state !== "Lobby" ? "playing" : isLocal ? "ready" : p.isReady ? "Ready" : "Not ready";
            return `<div class="seat ${t}"><span class="bar"></span>${avatarHtml(p, 34)}<div class="who text-truncate">${esc(p.username)}${p.username === cfg.me ? ' <span class="text-muted fw-normal">(you)</span>' : ""}</div>
                    <span class="state ${p.isReady || isLocal ? "ok" : ""}">${st}</span></div>`;
        };
        $("seats").innerHTML = seat("A") + seat("B");
        const spectators = s.players.filter(p => !p.team);
        $("spectators").textContent = spectators.length ? `Watching: ${spectators.map(p => p.username).join(", ")}` : "";

        // ready / start button
        const m = me();
        const inLobby = s.state === "Lobby";
        readyBtn.classList.toggle("d-none", !(inLobby && myTeam));
        readyBtn.textContent = isLocal ? "Start match" : m && m.isReady ? "Waiting for opponent · tap to cancel" : "I'm ready";
        readyBtn.classList.toggle("waiting", !isLocal && !!(m && m.isReady));

        let hint;
        if (!inLobby) hint = "Match in progress";
        else if (!myTeam) hint = "You're watching – the match starts when both players are ready";
        else if (isLocal) hint = "You play Red, your friend plays Blue on this screen";
        else if (!playerOf("A") || !playerOf("B")) hint = `Share code ${cfg.code} with a friend`;
        else hint = "Match starts when both players are ready";
        $("lobbyHint").textContent = hint;

        renderPlaza();
    }

    // ---------------------------------------------------------------- PLAZA (avatars walking around)
    const walkers = new Map();
    function renderPlaza() {
        const names = new Set(snap.players.map(p => p.username));
        for (const [name, el] of walkers) if (!names.has(name)) { el.remove(); walkers.delete(name); }
        for (const p of snap.players) {
            let el = walkers.get(p.username);
            if (!el) {
                el = document.createElement("div");
                el.className = "walker" + (p.username === cfg.me ? " me" : "");
                plaza.appendChild(el);
                walkers.set(p.username, el);
                placeWalker(el, p.x, p.y);
            }
            el.innerHTML = `<span class="tag">${esc(p.username)}</span>${avatarHtml(p, 38)}`;
            placeWalker(el, p.x, p.y);
        }
    }
    function placeWalker(el, x, y) {
        el.style.left = (x * 100) + "%";
        el.style.top = (y * 100) + "%";
    }
    function movePlazaAvatar(name, x, y) {
        const el = walkers.get(name);
        if (!el) return;
        placeWalker(el, x, y);
    }
    plaza.addEventListener("click", e => {
        const r = plaza.getBoundingClientRect();
        const x = (e.clientX - r.left) / r.width, y = (e.clientY - r.top) / r.height;
        movePlazaAvatar(cfg.me, Math.min(.95, Math.max(.05, x)), Math.min(.92, Math.max(.08, y)));   // move now, server confirms
        connection.invoke("Move", cfg.code, x, y).catch(() => { });
    });

    readyBtn.addEventListener("click", () =>
        connection.invoke("SetReady", cfg.code).catch(err => msg(cleanError(err))));

    // ---------------------------------------------------------------- GAME header / clock
    function renderGameHeader() {
        const s = snap;
        $("scoreA").textContent = s.scoreA;
        $("scoreB").textContent = s.scoreB;
        const a = playerOf("A"), b = playerOf("B");
        $("nameA").textContent = a ? a.username : "Red";
        $("nameB").textContent = isLocal ? "Guest" : b ? b.username : "Blue";
        if (a) $("avA").textContent = a.face;
        if (b) $("avB").textContent = b.face;

        banner.classList.remove("A", "B");
        if (s.state === "Lobby") { banner.textContent = "Waiting…"; return; }
        banner.classList.add(s.turn);
        if (myTeam == null) banner.textContent = `${teamName(s.turn)}'s turn`;
        else if (isLocal) banner.textContent = `${teamName(s.turn)}'s turn – pass the device`;
        else if (s.turn === myTeam) banner.textContent = "Your turn!";
        else banner.textContent = `${(playerOf(s.turn) || {}).username || "Opponent"} is aiming…`;
        $("gameHint").textContent = canShoot() || (isLocal && myTeam)
            ? "Drag one of your discs back, let go to shoot"
            : "Wait for your turn";
    }

    function setClock(seconds) {
        clearInterval(clockTimer);
        clockLeft = seconds;
        drawClock();
        if (seconds == null) return;
        clockTimer = setInterval(() => {
            if (clockLeft > 0) clockLeft--;
            drawClock();
            if (clockLeft <= 0 && !timeUpSent && myTeam && snap && snap.state === "Aiming" && !animating) {
                timeUpSent = true;
                connection.invoke("ClaimTimeUp", cfg.code).catch(() => { timeUpSent = false; });
            }
        }, 1000);
    }
    function drawClock() {
        const el = $("clock");
        if (clockLeft == null) { el.textContent = "--:--"; return; }
        const m = Math.floor(clockLeft / 60), s = Math.floor(clockLeft % 60);
        el.textContent = `${m}:${String(s).padStart(2, "0")}`;
        el.parentElement.classList.toggle("low", clockLeft <= 15);
    }

    // ---------------------------------------------------------------- input (drag & release)
    function toPitch(e) {
        const r = canvas.getBoundingClientRect();
        let x = (e.clientX - r.left) * W / r.width, y = (e.clientY - r.top) * H / r.height;
        if (flipped()) { x = W - x; y = H - y; }
        return { x, y };
    }

    canvas.addEventListener("pointerdown", e => {
        if (!canShoot() || !pos) return;
        const p = toPitch(e);
        const [from, to] = discRange(snap.turn);
        let best = -1, bestD = 1e9;
        for (let i = from; i <= to; i++) {
            const d = Math.hypot(pos[i * 2] - p.x, pos[i * 2 + 1] - p.y);
            if (d < DISC_R + 14 && d < bestD) { best = i; bestD = d; }
        }
        if (best < 0) return;
        drag = { index: best, x: pos[best * 2], y: pos[best * 2 + 1] };
        pointer = p;
        canvas.setPointerCapture(e.pointerId);
        e.preventDefault();
    });
    canvas.addEventListener("pointermove", e => { if (drag) pointer = toPitch(e); });
    canvas.addEventListener("pointerup", () => {
        if (!drag) return;
        const pull = clampPull(drag.x - pointer.x, drag.y - pointer.y);
        const vx = pull.x * POWER, vy = pull.y * POWER, index = drag.index;
        drag = null; pointer = null;
        if (Math.hypot(vx, vy) < 0.8) return;          // too small = cancel
        waitingForShot = true;
        shotsTaken++;
        connection.invoke("Flick", cfg.code, index, vx, vy).catch(err => {
            waitingForShot = false;
            msg(cleanError(err));
        });
    });
    canvas.addEventListener("pointercancel", () => { drag = null; pointer = null; });

    function clampPull(dx, dy) {
        const m = Math.hypot(dx, dy);
        return m > MAX_PULL ? { x: dx / m * MAX_PULL, y: dy / m * MAX_PULL } : { x: dx, y: dy };
    }

    // ---------------------------------------------------------------- animation
    function play(frames) {
        return new Promise(resolve => {
            if (!frames || !frames.length) return resolve();
            animating = true;
            const step = frames.length > 400 ? 3 : 2;
            let i = 0;
            const tick = () => {
                pos = Float32Array.from(frames[Math.min(i, frames.length - 1)]);
                i += step;
                if (i < frames.length) requestAnimationFrame(tick);
                else { pos = Float32Array.from(frames[frames.length - 1]); animating = false; resolve(); }
            };
            requestAnimationFrame(tick);
        });
    }

    let flashText = null;
    function flash(text) {
        flashText = text;
        return new Promise(r => setTimeout(() => { flashText = null; r(); }, 1300));
    }
    function goalText(team) {
        const p = playerOf(team);
        return "GOAL! " + (isLocal || !p ? teamName(team) : p.username);
    }

    // ---------------------------------------------------------------- drawing
    function draw(t) {
        ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
        ctx.clearRect(0, 0, W, H);
        if (flipped()) { ctx.translate(W, H); ctx.rotate(Math.PI); }

        ctx.fillStyle = PITCH; ctx.fillRect(0, 0, W, H);
        roundRect(M0, FY0 - 14, M1 - M0, 12, 6); ctx.fillStyle = BLUE; ctx.fill();
        roundRect(M0, FY1 + 2, M1 - M0, 12, 6); ctx.fillStyle = RED; ctx.fill();
        ctx.strokeStyle = LINE; ctx.lineWidth = 2;
        roundRect(FX0, FY0, FX1 - FX0, FY1 - FY0, 18); ctx.stroke();
        ctx.beginPath(); ctx.moveTo(FX0, H / 2); ctx.lineTo(FX1, H / 2); ctx.stroke();
        ctx.beginPath(); ctx.arc(W / 2, H / 2, 40, 0, Math.PI * 2); ctx.stroke();
        roundRect(115, FY0, 130, 56, 10); ctx.stroke();
        roundRect(115, FY1 - 56, 130, 56, 10); ctx.stroke();

        if (pos) {
            if (drag && pointer) {
                const pull = clampPull(drag.x - pointer.x, drag.y - pointer.y);
                const m = Math.hypot(pull.x, pull.y), a = Math.atan2(pull.y, pull.x);
                ctx.fillStyle = "rgba(31,61,51,.08)";
                ctx.beginPath(); ctx.arc(drag.x, drag.y, DISC_R + m * 0.25, 0, Math.PI * 2); ctx.fill();
                ctx.strokeStyle = "#1F3D33"; ctx.lineWidth = 2.5; ctx.lineCap = "round"; ctx.setLineDash([1, 7]);
                ctx.beginPath(); ctx.moveTo(drag.x, drag.y); ctx.lineTo(drag.x + Math.cos(a) * m * 1.3, drag.y + Math.sin(a) * m * 1.3); ctx.stroke();
                ctx.setLineDash([]);
            }
            const highlight = canShoot() ? snap.turn : null;
            for (let i = 0; i <= BALL; i++) drawBody(i, highlight);
            if (highlight && !drag && shotsTaken === 0) drawHandHint(t || 0);
        }

        if (flashText) {
            ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
            ctx.font = "600 22px 'Plus Jakarta Sans', system-ui, sans-serif"; ctx.textAlign = "center";
            const tw = ctx.measureText(flashText).width + 48;
            roundRect(W / 2 - tw / 2, H / 2 - 26, tw, 52, 26); ctx.fillStyle = "#1F3D33"; ctx.fill();
            ctx.fillStyle = "#fff"; ctx.fillText(flashText, W / 2, H / 2 + 8);
        }
        requestAnimationFrame(draw);
    }

    // Animated "pull back" hint on the disc closest to the ball (first shot only)
    function drawHandHint(t) {
        const [from, to] = discRange(snap.turn);
        const bx = pos[BALL * 2], by = pos[BALL * 2 + 1];
        let best = from, bestD = 1e9;
        for (let i = from; i <= to; i++) {
            const d = Math.hypot(pos[i * 2] - bx, pos[i * 2 + 1] - by);
            if (d < bestD) { best = i; bestD = d; }
        }
        const x = pos[best * 2], y = pos[best * 2 + 1];
        const ang = Math.atan2(y - by, x - bx);                 // away from the ball
        const k = (Math.sin(t / 380) + 1) / 2;                  // 0..1 loop
        const hx = x + Math.cos(ang) * 55 * k, hy = y + Math.sin(ang) * 55 * k;
        ctx.strokeStyle = "rgba(31,61,51,.45)"; ctx.lineWidth = 2; ctx.lineCap = "round"; ctx.setLineDash([1, 6]);
        ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(hx, hy); ctx.stroke(); ctx.setLineDash([]);
        ctx.fillStyle = "rgba(31,61,51,.85)";
        ctx.beginPath(); ctx.arc(hx, hy, 9, 0, Math.PI * 2); ctx.fill();
        ctx.strokeStyle = "#fff"; ctx.lineWidth = 2.5; ctx.beginPath(); ctx.arc(hx, hy, 9, 0, Math.PI * 2); ctx.stroke();
    }

    function drawBody(i, highlightTeam) {
        const x = pos[i * 2], y = pos[i * 2 + 1];
        const isBall = i === BALL, r = isBall ? BALL_R : DISC_R;
        ctx.fillStyle = "rgba(31,61,51,.10)";
        ctx.beginPath(); ctx.arc(x, y + 2.5, r + 1, 0, Math.PI * 2); ctx.fill();
        if (isBall) {
            ctx.fillStyle = "#1D1D1F"; ctx.beginPath(); ctx.arc(x, y, r - 1, 0, Math.PI * 2); ctx.fill();
            ctx.strokeStyle = "#fff"; ctx.lineWidth = 3; ctx.beginPath(); ctx.arc(x, y, r - 1, 0, Math.PI * 2); ctx.stroke();
            return;
        }
        const team = i <= 4 ? "A" : "B", col = team === "A" ? RED : BLUE;
        if (highlightTeam === team) {
            ctx.strokeStyle = col; ctx.globalAlpha = .35 + .25 * Math.sin(performance.now() / 300); ctx.lineWidth = 2;
            ctx.beginPath(); ctx.arc(x, y, r + 6, 0, Math.PI * 2); ctx.stroke(); ctx.globalAlpha = 1;
        }
        ctx.fillStyle = col; ctx.beginPath(); ctx.arc(x, y, r - 1.5, 0, Math.PI * 2); ctx.fill();
        ctx.strokeStyle = "#fff"; ctx.lineWidth = 3; ctx.beginPath(); ctx.arc(x, y, r - 1.5, 0, Math.PI * 2); ctx.stroke();
    }

    function roundRect(x, y, w, h, r) {
        ctx.beginPath();
        ctx.moveTo(x + r, y); ctx.arcTo(x + w, y, x + w, y + h, r); ctx.arcTo(x + w, y + h, x, y + h, r);
        ctx.arcTo(x, y + h, x, y, r); ctx.arcTo(x, y, x + w, y, r); ctx.closePath();
    }

    // ---------------------------------------------------------------- RESULT screen
    function showResult(summary, abandoned) {
        showingResult = true;
        let icon = "bi-trophy", tone = "", title;
        if (abandoned) { icon = "bi-door-open"; tone = "neutral"; title = "Match abandoned"; }
        else if (summary.winner === "Draw") { icon = "bi-hand-thumbs-up"; tone = "neutral"; title = "It's a draw"; }
        else {
            const winTeam = summary.winner === "Red" ? "A" : "B";
            if (isLocal || !myTeam) title = `${summary.winner} wins`;
            else if (winTeam === myTeam) title = "You win";
            else { icon = "bi-emoji-frown"; tone = "lose"; title = "You lose"; }
        }
        const mine = summary.players.find(p => p.username === cfg.me);
        const names = `${esc((playerOf("A") || {}).username || "Red")} vs ${esc(isLocal ? "Guest" : (playerOf("B") || {}).username || "Blue")}`;
        let box = "";
        if (abandoned) {
            box = `<div class="res-box"><div class="res-row">A player left the room. No rewards this time.</div></div>`;
        } else if (mine) {
            box = `<div class="res-box">
                <div class="res-row"><span>XP earned</span><b>+${mine.xp}</b></div>
                <div class="res-row"><span>Coins</span><b>+${mine.coins}</b></div>
                ${mine.leveledUp ? `<div class="res-row"><span>Level up</span><b>Level ${mine.level}</b></div>` : ""}
                <div class="res-bar"><div id="resBar" style="width:0%"></div></div>
                <div class="gs-muted mt-1">Level ${mine.level} · ${mine.totalXP % 500} / 500 XP</div></div>`;
        } else {
            box = `<div class="res-box">${summary.players.map(p =>
                `<div class="res-row"><span>${esc(p.username)}</span><b>+${p.xp} XP</b></div>`).join("")}</div>`;
        }
        screens.result.innerHTML = `
            <div class="res-icon ${tone}"><i class="bi ${icon}"></i></div>
            <div class="res-title">${title}</div>
            <div class="res-score">${summary.scoreA} – ${summary.scoreB}</div>
            <div class="gs-muted">${names} · ${esc(cfg.modeName)}</div>
            ${box}
            ${myTeam ? `<button class="gs-btn gs-btn-main" id="againBtn" type="button">Play again</button>` : ""}
            <button class="gs-btn gs-btn-ghost" id="lobbyBtn" type="button">Back to lobby</button>
            <a class="gs-muted" href="${cfg.matchUrl}${summary.matchId}">View match details</a>`;
        show("result");
        const bar = $("resBar");
        if (bar && mine) setTimeout(() => bar.style.width = Math.round((mine.totalXP % 500) / 5) + "%", 100);   // progress to next level
        const again = $("againBtn");
        if (again) again.onclick = () => { showingResult = false; show("lobby"); readyBtn.click(); };
        $("lobbyBtn").onclick = () => { showingResult = false; show("lobby"); };
    }

    // ---------------------------------------------------------------- emotes
    const emoteMenu = $("emoteMenu");
    function closeEmoteMenu() { emoteMenu.classList.add("d-none"); }
    document.querySelectorAll(".emote-open").forEach(b => b.addEventListener("click", e => {
        e.stopPropagation();
        emoteMenu.classList.toggle("d-none");
    }));
    document.querySelectorAll(".emote-btn").forEach(b => b.addEventListener("click", () => {
        closeEmoteMenu();
        connection.invoke("SendEmote", cfg.code, b.dataset.emote).catch(() => { });
    }));
    document.addEventListener("click", e => { if (!emoteMenu.contains(e.target)) closeEmoteMenu(); });

    function showEmote(e) {
        // in the lobby: bubble above the avatar; in the game: bubble on the pitch
        if (!screens.lobby.classList.contains("d-none")) {
            const el = walkers.get(e.username);
            if (el) {
                const b = document.createElement("div");
                b.className = "bubble";
                b.textContent = e.text;
                el.appendChild(b);
                setTimeout(() => b.remove(), 2300);
                return;
            }
        }
        const b = document.createElement("div");
        b.className = "emote-bubble";
        b.textContent = `${e.username}: ${e.text}`;
        let bottom = e.team === "A";
        if (flipped()) bottom = !bottom;
        b.style[bottom ? "bottom" : "top"] = "60px";
        $("emoteLayer").appendChild(b);
        setTimeout(() => b.remove(), 2300);
    }

    // ---------------------------------------------------------------- invite modal (QR + copy)
    const qrModal = $("qrModal");
    const qrBtn = $("qrBtn");
    if (qrBtn) qrBtn.onclick = () => qrModal.classList.remove("d-none");
    $("qrClose").onclick = () => qrModal.classList.add("d-none");
    qrModal.addEventListener("click", e => { if (e.target === qrModal) qrModal.classList.add("d-none"); });
    if (window.qrcode) {
        const qr = qrcode(0, "M");
        qr.addData($("joinUrl").textContent.trim());
        qr.make();
        $("qr").innerHTML = qr.createSvgTag({ cellSize: 4, margin: 2, scalable: true });
    }
    $("copyBtn").onclick = () => {
        const text = $("joinUrl").textContent.trim(), btn = $("copyBtn");
        (navigator.clipboard ? navigator.clipboard.writeText(text) : Promise.reject())
            .then(() => { btn.textContent = "Copied!"; setTimeout(() => btn.textContent = "Copy link", 1500); })
            .catch(() => prompt("Copy this link:", text));
    };

    // ---------------------------------------------------------------- helpers
    function msg(t) {
        const el = $("gameMsg");
        el.textContent = t || "";
        if (t) setTimeout(() => { if (el.textContent === t) el.textContent = ""; }, 5000);
    }
    function esc(s) { return String(s ?? "").replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c])); }

    window.addEventListener("beforeunload", () => { try { connection.stop(); } catch { } });

    requestAnimationFrame(draw);
    start();
})();
