const COMMON_DOMAINS = [
  "gmail.com",
  "outlook.com",
  "hotmail.com",
  "yahoo.com",
  "icloud.com",
];

/**
 * Edit distance between two strings, using the usual two-row dynamic
 * programming table. Small helper so the suggestion needs no dependency.
 */
function editDistance(a: string, b: string): number {
  let previous = Array.from({ length: b.length + 1 }, (_, index) => index);

  for (let i = 1; i <= a.length; i += 1) {
    const current = [i];

    for (let j = 1; j <= b.length; j += 1) {
      const substitution = previous[j - 1] + (a[i - 1] === b[j - 1] ? 0 : 1);
      current[j] = Math.min(
        previous[j] + 1,
        current[j - 1] + 1,
        substitution
      );
    }

    previous = current;
  }

  return previous[b.length];
}

/**
 * A likely correction for a misspelled mail domain, or null when the domain is
 * already common or too different from every known one. The local part is
 * preserved as typed; only the domain is compared and replaced.
 */
export function suggestEmailDomain(email: string): string | null {
  const trimmed = email.trim();
  const at = trimmed.lastIndexOf("@");

  if (at <= 0 || at === trimmed.length - 1) {
    return null;
  }

  const local = trimmed.slice(0, at);
  const domain = trimmed.slice(at + 1).toLowerCase();

  if (COMMON_DOMAINS.includes(domain)) {
    return null;
  }

  let suggestion: string | null = null;
  let bestDistance = Number.POSITIVE_INFINITY;

  for (const candidate of COMMON_DOMAINS) {
    const distance = editDistance(domain, candidate);
    // A short domain allows only a one-character mistake; a longer one can
    // also absorb a two-character typo without matching unrelated names.
    const limit = candidate.length <= 8 ? 1 : 2;

    if (distance <= limit && distance < bestDistance) {
      suggestion = candidate;
      bestDistance = distance;
    }
  }

  return suggestion ? `${local}@${suggestion}` : null;
}
