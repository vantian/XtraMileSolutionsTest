/**
 * Vitest setup: adds DOM matchers (toBeInTheDocument, …), unmounts rendered trees after each test, and makes Motion
 * finish every animation instantly. Tests assert behaviour and final state, never animation timing; skipping keeps
 * them fast and deterministic (jsdom has no real frame clock).
 */
import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { MotionGlobalConfig } from 'motion/react'
import { afterEach } from 'vitest'

MotionGlobalConfig.skipAnimations = true

afterEach(() => {
  cleanup()
})
