/**
 * Shared animation tokens for Motion for React (seconds), mirroring the CSS easing token.
 * Standard UI transitions stay within 150–300 ms and weather-theme changes within 500–800 ms (PRD §7).
 */
export const durations = {
  fast: 0.15,
  standard: 0.25,
  slow: 0.3,
  theme: 0.7,
} as const

/** `--ease-standard` as a cubic-bezier tuple for Motion. */
export const easeStandard = [0.2, 0, 0, 1] as const
