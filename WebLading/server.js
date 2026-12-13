import "dotenv/config";
import path from "node:path";
import { fileURLToPath } from "node:url";
import fs from "node:fs/promises";
import crypto from "node:crypto";

import express from "express";
import session from "express-session";
import helmet from "helmet";
import { getMongo, isMongoEnabled, toObjectId } from "./db.js";
import { hashPassword, verifyPassword } from "./auth.js";

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);

const app = express();
const PORT = process.env.PORT ? Number(process.env.PORT) : 3000;

// GDD Level EXP milestones (khớp PlayerStats.cs)
const EXP_MILESTONES = [0, 100, 300, 650, 1150, 1850, 2750, 3950, 5450, 7450];

app.set("view engine", "ejs");
app.set("views", path.join(__dirname, "views"));

app.use(helmet({ contentSecurityPolicy: false }));
app.use(express.urlencoded({ extended: false }));
app.use(express.json());
app.use(express.static(path.join(__dirname, "public")));
app.use(
  session({
    name: "tetra.sid",
    secret: process.env.SESSION_SECRET || "tetra-dev-secret-change-me",
    resave: false,
    saveUninitialized: false,
    cookie: { httpOnly: true, sameSite: "lax", maxAge: 1000 * 60 * 60 * 24 * 7 }
  })
);

// Inject session state into every EJS template
app.use((req, res, next) => {
  res.locals.sessionUser = req.session?.userId
    ? {
        id: req.session.userId,
        username: req.session.username || "Vessel",
        source: req.session.authSource || "local"
      }
    : null;
  res.locals.currentPath = req.path;
  res.locals.mongoEnabled = isMongoEnabled();
  next();
});

// ==================== DATA HELPERS ====================
const USERS_JSON_PATH = path.join(__dirname, "data", "users.json");

async function readLocalUsers() {
  try {
    const raw = await fs.readFile(USERS_JSON_PATH, "utf-8");
    const data = JSON.parse(raw);
    return Array.isArray(data?.users) ? data.users : [];
  } catch {
    return [];
  }
}

async function writeLocalUsers(users) {
  await fs.writeFile(USERS_JSON_PATH, JSON.stringify({ users }, null, 2), "utf-8");
}

function getNextLevelExp(level) {
  const lvl = Math.max(1, Number(level) || 1);
  if (lvl < EXP_MILESTONES.length) return EXP_MILESTONES[lvl];
  return EXP_MILESTONES[EXP_MILESTONES.length - 1];
}

function getPrevLevelExp(level) {
  const lvl = Math.max(1, Number(level) || 1);
  const idx = Math.min(lvl - 1, EXP_MILESTONES.length - 1);
  return EXP_MILESTONES[idx];
}

function formatPlayTime(seconds) {
  const total = Math.max(0, Math.floor(Number(seconds) || 0));
  const h = Math.floor(total / 3600);
  const m = Math.floor((total % 3600) / 60);
  const s = total % 60;
  if (h > 0) return `${h}h ${String(m).padStart(2, "0")}m`;
  if (m > 0) return `${m}m ${String(s).padStart(2, "0")}s`;
  return `${s}s`;
}

function computeDerivedStats(base, extra) {
  const totalSTR = (base.STR || 10) + (extra.STR || 0);
  const totalAGI = (base.AGI || 5) + (extra.AGI || 0);
  const totalDEF = (base.DEF || 100) + (extra.DEF || 0);
  const totalINT = (base.INT || 50) + (extra.INT || 0);

  const maxHP = (base.DEF || 100) + (extra.DEF || 0) * 10;
  const maxMP = (base.INT || 50) + (extra.INT || 0) * 5;
  const bonusMeleeDamage = totalSTR * 2;
  const critRatePercent = Number((5 + totalAGI * 0.5).toFixed(1));
  const attackSpeedBonus = totalAGI;
  const manaRegen = Number((1 + totalINT * 0.2).toFixed(1));

  return {
    totalSTR,
    totalAGI,
    totalDEF,
    totalINT,
    maxHP,
    maxMP,
    bonusMeleeDamage,
    critRatePercent,
    critDamagePercent: 150,
    attackSpeedBonus,
    manaRegen
  };
}

function normalizeMongoUser(userDoc, progressDoc) {
  const userId = userDoc?._id?.toString?.() || null;
  const username = userDoc?.Username ?? userDoc?.username ?? "Vessel";
  const email = userDoc?.Email ?? userDoc?.email ?? "";

  const baseStats = {
    DEF: progressDoc?.BaseDEF ?? 100,
    INT: progressDoc?.BaseINT ?? 50,
    STR: progressDoc?.BaseSTR ?? 10,
    AGI: progressDoc?.BaseAGI ?? 5
  };
  const extraStats = {
    DEF: progressDoc?.ExtraDEF ?? 0,
    INT: progressDoc?.ExtraINT ?? 0,
    STR: progressDoc?.ExtraSTR ?? 0,
    AGI: progressDoc?.ExtraAGI ?? 0
  };
  const derived = computeDerivedStats(baseStats, extraStats);

  const playerLevel = progressDoc?.PlayerLevel ?? progressDoc?.CurrentLevel ?? 1;
  const exp = progressDoc?.CurrentExp ?? 0;
  const nextLevelExp = getNextLevelExp(playerLevel);
  const prevLevelExp = getPrevLevelExp(playerLevel);
  const expSpan = Math.max(1, nextLevelExp - prevLevelExp);
  const expProgressPercent =
    playerLevel >= EXP_MILESTONES.length
      ? 100
      : Math.min(100, Math.max(0, Math.round(((exp - prevLevelExp) / expSpan) * 100)));

  const maxHP = progressDoc?.MaxHealth || derived.maxHP;
  const currentHP = Math.min(maxHP, progressDoc?.CurrentHealth ?? maxHP);
  const maxMP = progressDoc?.MaxMana || derived.maxMP;
  const currentMP = Math.min(maxMP, progressDoc?.CurrentMana ?? maxMP);

  return {
    id: userId,
    source: "mongo",
    username,
    email,
    displayName: email || username,
    level: playerLevel,
    currentMapLevel: progressDoc?.CurrentLevel ?? 1,
    currentScene: progressDoc?.CurrentScene || "hubMap",
    exp,
    nextLevelExp,
    expProgressPercent,
    unspentStatPoints: progressDoc?.UnspentStatPoints ?? 0,
    coin: progressDoc?.Coins ?? 0,
    score: progressDoc?.Score ?? 0,
    enemiesKilled: progressDoc?.EnemiesKilled ?? 0,
    totalPlayTime: progressDoc?.TotalPlayTime ?? 0,
    totalPlayTimeFormatted: formatPlayTime(progressDoc?.TotalPlayTime ?? 0),
    hp: { current: currentHP, max: maxHP },
    mp: { current: currentMP, max: maxMP },
    baseStats,
    extraStats,
    derived,
    collectedGems: Array.isArray(progressDoc?.CollectedGems) ? progressDoc.CollectedGems : [],
    defeatedBosses: Array.isArray(progressDoc?.DefeatedBosses) ? progressDoc.DefeatedBosses : [],
    tetraCoreRestored: Boolean(progressDoc?.TetraCoreRestored),
    lastSavedAt: progressDoc?.LastSavedAt ?? null,
    createdAt: userDoc?.CreatedAt ?? null
  };
}

function normalizeLocalUser(u) {
  const baseStats = u.baseStats || { DEF: 100, INT: 50, STR: 10, AGI: 5 };
  const extraStats = u.extraStats || {
    DEF: u.stats?.defense ?? 0,
    INT: u.stats?.intelligence ?? 0,
    STR: u.stats?.strength ?? 0,
    AGI: u.stats?.agility ?? 0
  };
  const derived = computeDerivedStats(baseStats, extraStats);
  const level = u.level ?? 1;
  const exp = u.exp ?? 0;
  const nextLevelExp = getNextLevelExp(level);
  const prevLevelExp = getPrevLevelExp(level);
  const expSpan = Math.max(1, nextLevelExp - prevLevelExp);
  const expProgressPercent =
    level >= EXP_MILESTONES.length
      ? 100
      : Math.min(100, Math.max(0, Math.round(((exp - prevLevelExp) / expSpan) * 100)));

  const maxHP = u.hp?.max || derived.maxHP;
  const currentHP = Math.min(maxHP, u.hp?.current ?? maxHP);
  const maxMP = u.mp?.max || derived.maxMP;
  const currentMP = Math.min(maxMP, u.mp?.current ?? maxMP);

  return {
    id: u.id,
    source: "local",
    username: u.username,
    email: u.email || "",
    displayName: u.displayName || u.username,
    level,
    currentMapLevel: u.currentMapLevel ?? 1,
    currentScene: u.currentScene || "hubMap",
    exp,
    nextLevelExp,
    expProgressPercent,
    unspentStatPoints: u.unspentStatPoints ?? 0,
    coin: u.coin ?? 0,
    score: u.score ?? 0,
    enemiesKilled: u.enemiesKilled ?? 0,
    totalPlayTime: u.totalPlayTime ?? 0,
    totalPlayTimeFormatted: formatPlayTime(u.totalPlayTime ?? 0),
    hp: { current: currentHP, max: maxHP },
    mp: { current: currentMP, max: maxMP },
    baseStats,
    extraStats,
    derived,
    collectedGems: Array.isArray(u.collectedGems) ? u.collectedGems : [],
    defeatedBosses: Array.isArray(u.defeatedBosses) ? u.defeatedBosses : [],
    tetraCoreRestored: Boolean(u.tetraCoreRestored),
    lastSavedAt: u.lastLoginAt ?? null,
    createdAt: u.createdAt ?? null
  };
}

async function fetchLeaderboard(limit = 10) {
  if (isMongoEnabled()) {
    try {
      const { db } = await getMongo();
      const progressDocs = await db
        .collection("PlayerProgress")
        .find({})
        .sort({ Score: -1, PlayerLevel: -1, EnemiesKilled: -1 })
        .limit(limit)
        .toArray();

      const usersCol = db.collection("Users");
      const rows = [];
      for (const p of progressDocs) {
        const oid = toObjectId(p.UserId);
        const u = oid ? await usersCol.findOne({ _id: oid }) : null;
        if (!u) continue;
        rows.push({
          username: u.Username ?? u.username ?? "Vessel",
          level: p.PlayerLevel ?? p.CurrentLevel ?? 1,
          score: p.Score ?? 0,
          gemsCount: Array.isArray(p.CollectedGems) ? p.CollectedGems.length : 0,
          enemiesKilled: p.EnemiesKilled ?? 0,
          tetraCoreRestored: Boolean(p.TetraCoreRestored)
        });
      }
      if (rows.length > 0) return rows;
    } catch (err) {
      console.warn("[Leaderboard] MongoDB fallback to local:", err.message);
    }
  }

  const localUsers = await readLocalUsers();
  return localUsers
    .map((u) => ({
      username: u.username,
      level: u.level ?? 1,
      score: u.score ?? 0,
      gemsCount: Array.isArray(u.collectedGems) ? u.collectedGems.length : 0,
      enemiesKilled: u.enemiesKilled ?? 0,
      tetraCoreRestored: Boolean(u.tetraCoreRestored)
    }))
    .sort((a, b) => b.score - a.score || b.level - a.level)
    .slice(0, limit);
}

async function resolveWindowsBuildFile() {
  const downloadsDir = path.join(__dirname, "public", "downloads");
  const preferred = path.join(downloadsDir, "Tetra_Shattered_Realm_v1.0.zip");
  try {
    const stat = await fs.stat(preferred);
    return { path: preferred, filename: "Tetra_Shattered_Realm_v1.0.zip", sizeBytes: stat.size };
  } catch {
    // Fallback: pick any .zip in public/downloads
    try {
      const files = await fs.readdir(downloadsDir);
      const zip = files.find((f) => f.toLowerCase().endsWith(".zip"));
      if (zip) {
        const full = path.join(downloadsDir, zip);
        const stat = await fs.stat(full);
        return { path: full, filename: zip, sizeBytes: stat.size };
      }
    } catch {
      // Directory missing
    }
    return null;
  }
}

async function loadSessionProfile(req) {
  const { userId, authSource } = req.session || {};
  if (!userId) return null;

  if (authSource === "mongo" && isMongoEnabled()) {
    const oid = toObjectId(userId);
    if (!oid) return null;
    const { db } = await getMongo();
    const userDoc = await db.collection("Users").findOne({ _id: oid });
    if (!userDoc) return null;
    const progressDoc = await db.collection("PlayerProgress").findOne({ UserId: userId });
    return normalizeMongoUser(userDoc, progressDoc);
  }

  const users = await readLocalUsers();
  const user = users.find((u) => u.id === userId);
  return user ? normalizeLocalUser(user) : null;
}

function requireAuth(req, res, next) {
  if (!req.session?.userId) return res.redirect("/login");
  next();
}

// ==================== ROUTES ====================

app.get("/", async (req, res) => {
  const leaderboard = await fetchLeaderboard(5);
  const buildInfo = await resolveWindowsBuildFile();
  res.render("index", { leaderboard, buildInfo });
});

app.get("/download", async (req, res) => {
  const buildInfo = await resolveWindowsBuildFile();
  const buildSizeMB = buildInfo ? (buildInfo.sizeBytes / (1024 * 1024)).toFixed(1) : null;
  res.render("download", { buildInfo, buildSizeMB, notFound: req.query.missing === "1" });
});

app.get("/download-game/windows", async (req, res) => {
  const buildInfo = await resolveWindowsBuildFile();
  if (!buildInfo) {
    return res.redirect("/download?missing=1");
  }
  res.download(buildInfo.path, buildInfo.filename, (err) => {
    if (err && !res.headersSent) {
      res.redirect("/download?missing=1");
    }
  });
});

app.get("/leaderboard", async (req, res) => {
  const leaderboard = await fetchLeaderboard(20);
  res.render("leaderboard", { leaderboard });
});

app.get("/login", (req, res) => {
  if (req.session?.userId) return res.redirect("/me");
  res.render("login", {
    error: null,
    success: req.query.registered === "1" ? "Đăng ký tài khoản thành công! Hãy đăng nhập để đồng bộ nhân vật." : null,
    username: req.query.u || ""
  });
});

app.post("/login", async (req, res) => {
  const username = String(req.body?.username || "").trim();
  const password = String(req.body?.password || "");

  if (!username || !password) {
    return res.status(400).render("login", {
      error: "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.",
      success: null,
      username
    });
  }

  // 1) Try MongoDB Atlas if configured
  if (isMongoEnabled()) {
    try {
      const { db } = await getMongo();
      const usersCol = db.collection("Users");
      const userDoc = await usersCol.findOne({ Username: username });

      if (userDoc) {
        const { valid, needsUpgrade } = await verifyPassword(password, userDoc.Password);
        if (valid) {
          const updateFields = { LastLoginAt: new Date() };
          if (needsUpgrade) {
            updateFields.Password = hashPassword(password);
          }
          await usersCol.updateOne({ _id: userDoc._id }, { $set: updateFields });

          req.session.userId = userDoc._id.toString();
          req.session.username = userDoc.Username;
          req.session.authSource = "mongo";
          return res.redirect("/me");
        }
        return res.status(401).render("login", {
          error: "Sai tên đăng nhập hoặc mật khẩu.",
          success: null,
          username
        });
      }
    } catch (err) {
      console.error("[Login] MongoDB error, checking local fallback:", err.message);
    }
  }

  // 2) Fallback to local users.json (demo / offline accounts)
  const localUsers = await readLocalUsers();
  const localUser = localUsers.find(
    (u) => String(u.username).toLowerCase() === username.toLowerCase()
  );

  if (localUser) {
    const { valid, needsUpgrade } = await verifyPassword(password, localUser.passwordHash);
    if (valid) {
      if (needsUpgrade) {
        localUser.passwordHash = hashPassword(password);
      }
      localUser.lastLoginAt = new Date().toISOString();
      await writeLocalUsers(localUsers).catch(() => {});

      req.session.userId = localUser.id;
      req.session.username = localUser.username;
      req.session.authSource = "local";
      return res.redirect("/me");
    }
  }

  return res.status(401).render("login", {
    error: "Sai tên đăng nhập hoặc mật khẩu.",
    success: null,
    username
  });
});

app.get("/register", (req, res) => {
  if (req.session?.userId) return res.redirect("/me");
  res.render("register", { error: null, username: "", email: "" });
});

app.post("/register", async (req, res) => {
  const username = String(req.body?.username || "").trim();
  const email = String(req.body?.email || "").trim();
  const password = String(req.body?.password || "");
  const confirmPassword = String(req.body?.confirmPassword || "");

  const renderErr = (error, status = 400) =>
    res.status(status).render("register", { error, username, email });

  if (!username || !password) {
    return renderErr("Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.");
  }
  if (!/^[a-zA-Z0-9_.-]{3,24}$/.test(username)) {
    return renderErr("Tên đăng nhập phải dài 3–24 ký tự (chữ cái, số, _, ., -).");
  }
  if (email && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
    return renderErr("Địa chỉ email không hợp lệ.");
  }
  if (password.length < 6) {
    return renderErr("Mật khẩu phải có tối thiểu 6 ký tự.");
  }
  if (password !== confirmPassword) {
    return renderErr("Mật khẩu xác nhận không khớp.");
  }

  const passwordHash = hashPassword(password);

  if (isMongoEnabled()) {
    try {
      const { db } = await getMongo();
      const usersCol = db.collection("Users");
      const progressCol = db.collection("PlayerProgress");

      const existing = await usersCol.findOne({ Username: username });
      if (existing) {
        return renderErr("Tên đăng nhập đã tồn tại, hãy chọn tên khác.", 409);
      }

      const now = new Date();
      const insertUser = await usersCol.insertOne({
        Username: username,
        Password: passwordHash,
        Email: email,
        CreatedAt: now,
        LastLoginAt: now
      });

      const userIdStr = insertUser.insertedId.toString();
      await progressCol.insertOne({
        UserId: userIdStr,
        CurrentLevel: 1,
        CurrentScene: "hubMap",
        PlayerX: 0,
        PlayerY: 0,
        Coins: 0,
        Score: 0,
        CurrentHealth: 100,
        MaxHealth: 100,
        CurrentMana: 50,
        MaxMana: 50,
        EnemiesKilled: 0,
        TotalPlayTime: 0,
        PlayerLevel: 1,
        CurrentExp: 0,
        UnspentStatPoints: 0,
        BaseDEF: 100,
        BaseINT: 50,
        BaseSTR: 10,
        BaseAGI: 5,
        ExtraDEF: 0,
        ExtraINT: 0,
        ExtraSTR: 0,
        ExtraAGI: 0,
        CollectedGems: [],
        DefeatedBosses: [],
        TetraCoreRestored: false,
        LastSavedAt: now
      });

      req.session.userId = userIdStr;
      req.session.username = username;
      req.session.authSource = "mongo";
      return res.redirect("/me");
    } catch (err) {
      console.error("[Register] MongoDB error:", err.message);
      return renderErr(`Không thể kết nối MongoDB Atlas (${err.message}).`, 503);
    }
  }

  // Local mode registration
  const localUsers = await readLocalUsers();
  if (localUsers.some((u) => String(u.username).toLowerCase() === username.toLowerCase())) {
    return renderErr("Tên đăng nhập đã tồn tại, hãy chọn tên khác.", 409);
  }

  const newUser = {
    id: `u_${crypto.randomBytes(6).toString("hex")}`,
    username,
    displayName: username,
    email,
    passwordHash,
    createdAt: new Date().toISOString(),
    lastLoginAt: new Date().toISOString(),
    level: 1,
    currentMapLevel: 1,
    currentScene: "hubMap",
    exp: 0,
    unspentStatPoints: 0,
    coin: 0,
    score: 0,
    enemiesKilled: 0,
    totalPlayTime: 0,
    hp: { current: 100, max: 100 },
    mp: { current: 50, max: 50 },
    baseStats: { DEF: 100, INT: 50, STR: 10, AGI: 5 },
    extraStats: { DEF: 0, INT: 0, STR: 0, AGI: 0 },
    collectedGems: [],
    defeatedBosses: [],
    tetraCoreRestored: false
  };

  localUsers.push(newUser);
  await writeLocalUsers(localUsers);

  req.session.userId = newUser.id;
  req.session.username = newUser.username;
  req.session.authSource = "local";
  return res.redirect("/me");
});

app.post("/logout", (req, res) => {
  req.session.destroy(() => res.redirect("/"));
});

app.get("/me", requireAuth, async (req, res) => {
  try {
    const profile = await loadSessionProfile(req);
    if (!profile) {
      return req.session.destroy(() => res.redirect("/login"));
    }
    res.render("me", { user: profile });
  } catch (err) {
    console.error("[/me] Error loading profile:", err.message);
    req.session.destroy(() => res.redirect("/login"));
  }
});

app.get("/api/me", requireAuth, async (req, res) => {
  try {
    const profile = await loadSessionProfile(req);
    if (!profile) return res.status(404).json({ error: "User not found" });
    res.json(profile);
  } catch (err) {
    res.status(500).json({ error: err.message });
  }
});

app.get("/api/leaderboard", async (req, res) => {
  const leaderboard = await fetchLeaderboard(20);
  res.json({ leaderboard });
});

app.listen(PORT, () => {
  console.log(`Tetra Web Portal running on http://localhost:${PORT} (MongoDB: ${isMongoEnabled() ? "ON" : "LOCAL MODE"})`);
});
