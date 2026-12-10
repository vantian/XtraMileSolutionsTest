import { AnimatePresence, motion, useReducedMotionConfig } from 'motion/react'
import { durations, easeStandard } from '../../../styles/motion.ts'
import type { WeatherTheme } from '../theme.ts'

/** Props for {@link WeatherBackdrop}. */
export interface WeatherBackdropProps {
  readonly theme: WeatherTheme
}

/**
 * Full-page animated background behind all content.
 *
 * - Theme changes cross-fade the gradient layers over {@link durations.theme} (700 ms; PRD range 500–800 ms). Only
 *   opacity is animated, which the compositor handles cheaply.
 * - Each theme adds a few ambient elements (sun glow, drifting clouds, rain streaks, twinkling stars) animated only
 *   with transform/opacity. They are a handful of DOM nodes, not a particle engine.
 * - With reduced motion (OS setting through `MotionConfig reducedMotion="user"`), ambient elements are not rendered at
 *   all; the gradient still changes so the theme stays meaningful.
 * - Purely decorative: `aria-hidden`, `pointer-events: none`, behind content (`-z-10`). Nothing depends on it.
 */
export function WeatherBackdrop({ theme }: WeatherBackdropProps) {
  const reduceMotion = useReducedMotionConfig() === true

  return (
    <div
      aria-hidden="true"
      data-theme={theme}
      data-motion={reduceMotion ? 'reduced' : 'full'}
      className="pointer-events-none fixed inset-0 -z-10 overflow-hidden"
    >
      <AnimatePresence initial={false}>
        <motion.div
          key={theme}
          className={`absolute inset-0 weather-bg-${theme}`}
          initial={{ opacity: 0 }}
          animate={{ opacity: 1 }}
          exit={{ opacity: 0 }}
          transition={{ duration: durations.theme, ease: easeStandard }}
        >
          {!reduceMotion && <Ambient theme={theme} />}
        </motion.div>
      </AnimatePresence>
    </div>
  )
}

/** Deterministic pseudo-random spread in [0, 1) for element `index`, so renders are pure and stable. */
const spread = (index: number, seed: number) => (((index + 1) * seed) % 97) / 97

/** Theme-specific decorative motion. Infinite loops are slow and low-amplitude to stay calm. */
function Ambient({ theme }: { readonly theme: WeatherTheme }) {
  switch (theme) {
    case 'sunny':
      return (
        <motion.div
          data-ambient="sun"
          className="absolute -top-24 -right-24 size-96 rounded-full bg-amber-300/30 blur-3xl"
          animate={{ scale: [1, 1.08, 1], opacity: [0.8, 1, 0.8] }}
          transition={{ duration: 8, repeat: Infinity, ease: 'easeInOut' }}
        />
      )
    case 'cloudy':
      return (
        <>
          {[0, 1, 2].map((index) => (
            <motion.div
              key={index}
              data-ambient="cloud"
              className="absolute h-40 w-96 rounded-full bg-white/10 blur-2xl"
              style={{ top: `${10 + index * 25}%`, left: `${-10 + index * 35}%` }}
              animate={{ x: [0, 40, 0] }}
              transition={{ duration: 18 + index * 4, repeat: Infinity, ease: 'easeInOut' }}
            />
          ))}
        </>
      )
    case 'rainy':
      return (
        <>
          {Array.from({ length: 24 }, (_, index) => (
            <motion.span
              key={index}
              data-ambient="rain"
              className="absolute top-0 h-16 w-px bg-linear-to-b from-transparent to-sky-200/40"
              style={{ left: `${spread(index, 37) * 100}%` }}
              initial={{ y: '-20vh' }}
              animate={{ y: '120vh' }}
              transition={{ duration: 1.1 + spread(index, 53) * 0.8, delay: spread(index, 71) * 2, repeat: Infinity, ease: 'linear' }}
            />
          ))}
        </>
      )
    case 'night':
      return (
        <>
          {Array.from({ length: 30 }, (_, index) => (
            <motion.span
              key={index}
              data-ambient="star"
              className="absolute size-0.5 rounded-full bg-white"
              style={{ left: `${spread(index, 41) * 100}%`, top: `${spread(index, 59) * 70}%` }}
              animate={{ opacity: [0.2, 0.9, 0.2] }}
              transition={{ duration: 3 + spread(index, 29) * 3, delay: spread(index, 83) * 3, repeat: Infinity, ease: 'easeInOut' }}
            />
          ))}
        </>
      )
    default:
      return null
  }
}
