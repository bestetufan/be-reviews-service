/**
 * Mirrors `PasswordPolicy` in `backend/ReviewService.Domain/Models`. Keep the
 * numbers in step: registration enforces both bounds, sign-in only the maximum,
 * because rejecting a stored password for being too short would lock out
 * accounts created before the policy existed.
 */
export const PASSWORD_MIN_LENGTH = 8;

export const PASSWORD_MAX_LENGTH = 64;
