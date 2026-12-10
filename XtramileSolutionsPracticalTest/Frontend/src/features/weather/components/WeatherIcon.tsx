import { Cloud, CloudRain, CloudSun, Moon, Sun, type LucideIcon } from 'lucide-react'
import { motion, useReducedMotionConfig } from 'motion/react'
import type { WeatherTheme } from '../theme.ts'

/** Icon and colour per theme. */
const icons: Record<WeatherTheme, { icon: LucideIcon; className: string }> = {
  sunny: { icon: Sun, className: 'text-amber-300' },
  cloudy: { icon: Cloud, className: 'text-slate-200' },
  rainy: { icon: CloudRain, className: 'text-sky-300' },
  night: { icon: Moon, className: 'text-indigo-200' },
  default: { icon: CloudSun, className: 'text-accent' },
}

/**
 * Large decorative weather icon with a gentle idle animation: the sun rotates slowly; the others float a few pixels.
 * Static under reduced motion. Decorative (`aria-hidden`): the condition is also given as text next to it.
 */
export function WeatherIcon({ theme }: { readonly theme: WeatherTheme }) {
  const reduceMotion = useReducedMotionConfig() === true
  const { icon: Icon, className } = icons[theme]
  const idle = theme === 'sunny' ? { rotate: 360 } : { y: [0, -4, 0] }

  return (
    <motion.span
      aria-hidden="true"
      data-icon={theme}
      className={`inline-flex ${className}`}
      {...(reduceMotion
        ? {}
        : {
            animate: idle,
            transition: { duration: theme === 'sunny' ? 40 : 4, repeat: Infinity, ease: theme === 'sunny' ? 'linear' : 'easeInOut' },
          })}
    >
      <Icon className="size-16 sm:size-20" strokeWidth={1.5} />
    </motion.span>
  )
}
