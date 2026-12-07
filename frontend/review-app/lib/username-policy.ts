/**
 * Mirrors `UsernamePolicy` in
 * `backend/ReviewService.Application/Users/UsernamePolicy.cs`. The API is the
 * authority; these values drive the form's native validation and the cooldown
 * hint so an obviously invalid submit never needs a round trip.
 */
export const USERNAME_MIN_LENGTH = 3;

export const USERNAME_MAX_LENGTH = 20;

export const USERNAME_COOLDOWN_DAYS = 30;

export const USERNAME_PATTERN = "[A-Za-z][A-Za-z0-9_]{2,19}";
