import crypto from "node:crypto";
import bcrypt from "bcryptjs";

const PBKDF2_PREFIX = "pbkdf2_sha256";
const DEFAULT_ITERATIONS = 100000;
const SALT_BYTES = 16;
const KEY_BYTES = 32;

/**
 * Hashes a password using PBKDF2-SHA256 in the exact format used by Unity's PasswordHasher.cs:
 *   pbkdf2_sha256$<iterations>$<base64Salt>$<base64Hash>
 */
export function hashPassword(password) {
  const salt = crypto.randomBytes(SALT_BYTES);
  const derived = crypto.pbkdf2Sync(String(password), salt, DEFAULT_ITERATIONS, KEY_BYTES, "sha256");
  return `${PBKDF2_PREFIX}$${DEFAULT_ITERATIONS}$${salt.toString("base64")}$${derived.toString("base64")}`;
}

/**
 * Verifies an input password against:
 *  1) Unity-compatible PBKDF2-SHA256 hashes (pbkdf2_sha256$...)
 *  2) Bcrypt hashes ($2a$, $2b$, $2y$)
 *  3) Legacy plaintext passwords (marks needsUpgrade = true for automatic migration)
 */
export async function verifyPassword(inputPassword, storedPassword) {
  if (!inputPassword || !storedPassword) {
    return { valid: false, needsUpgrade: false };
  }

  const input = String(inputPassword);
  const stored = String(storedPassword);

  // 1) PBKDF2-SHA256 (cross-compatible with Unity PasswordHasher.cs)
  if (stored.startsWith(`${PBKDF2_PREFIX}$`)) {
    const parts = stored.split("$");
    if (parts.length !== 4) return { valid: false, needsUpgrade: false };
    const iterations = Number(parts[1]);
    if (!Number.isInteger(iterations) || iterations < 1000) {
      return { valid: false, needsUpgrade: false };
    }
    try {
      const salt = Buffer.from(parts[2], "base64");
      const expected = Buffer.from(parts[3], "base64");
      const actual = crypto.pbkdf2Sync(input, salt, iterations, expected.length, "sha256");
      const valid = actual.length === expected.length && crypto.timingSafeEqual(actual, expected);
      return { valid, needsUpgrade: false };
    } catch {
      return { valid: false, needsUpgrade: false };
    }
  }

  // 2) Bcrypt ($2a$, $2b$, $2y$)
  if (stored.startsWith("$2a$") || stored.startsWith("$2b$") || stored.startsWith("$2y$")) {
    try {
      const valid = await bcrypt.compare(input, stored);
      return { valid, needsUpgrade: false };
    } catch {
      return { valid: false, needsUpgrade: false };
    }
  }

  // 3) Legacy plaintext fallback (migrates transparently to PBKDF2 on login)
  if (input === stored) {
    return { valid: true, needsUpgrade: true };
  }

  return { valid: false, needsUpgrade: false };
}
