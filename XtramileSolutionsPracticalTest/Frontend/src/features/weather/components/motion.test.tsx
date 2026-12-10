import { render } from '@testing-library/react'
import { MotionConfig } from 'motion/react'
import { describe, expect, it } from 'vitest'
import type { WeatherTheme } from '../theme.ts'
import { WeatherBackdrop } from './WeatherBackdrop.tsx'
import { WeatherIcon } from './WeatherIcon.tsx'

/** Renders the backdrop and icon under a fixed reduced-motion policy. */
function renderThemed(theme: WeatherTheme, reducedMotion: 'always' | 'never') {
  return render(
    <MotionConfig reducedMotion={reducedMotion}>
      <WeatherBackdrop theme={theme} />
      <WeatherIcon theme={theme} />
    </MotionConfig>,
  )
}

describe('WeatherBackdrop', () => {
  it.each([
    ['sunny', 'sun', 1],
    ['cloudy', 'cloud', 3],
    ['rainy', 'rain', 24],
    ['night', 'star', 30],
  ] as const)('renders the %s theme with its ambient elements', (theme, ambient, count) => {
    // Act
    const { container } = renderThemed(theme, 'never')

    // Assert: theme exposed for styling/tests, a few decorative nodes only (no particle engine), hidden from AT.
    const backdrop = container.querySelector('[data-theme]')
    expect(backdrop).toHaveAttribute('data-theme', theme)
    expect(backdrop).toHaveAttribute('aria-hidden', 'true')
    expect(backdrop).toHaveAttribute('data-motion', 'full')
    expect(container.querySelectorAll(`[data-ambient="${ambient}"]`)).toHaveLength(count)
    expect(container.querySelector(`.weather-bg-${theme}`)).not.toBeNull()
  })

  it('renders no ambient elements for the fallback theme', () => {
    const { container } = renderThemed('default', 'never')
    expect(container.querySelectorAll('[data-ambient]')).toHaveLength(0)
  })

  it('drops all decorative animation under reduced motion but keeps the theme', () => {
    // Act
    const { container } = renderThemed('rainy', 'always')

    // Assert: theme colours still apply; nothing moves.
    const backdrop = container.querySelector('[data-theme]')
    expect(backdrop).toHaveAttribute('data-theme', 'rainy')
    expect(backdrop).toHaveAttribute('data-motion', 'reduced')
    expect(container.querySelectorAll('[data-ambient]')).toHaveLength(0)
  })
})

describe('WeatherIcon', () => {
  it('shows the icon for the theme, decorative only', () => {
    const { container } = renderThemed('night', 'never')
    const icon = container.querySelector('[data-icon]')
    expect(icon).toHaveAttribute('data-icon', 'night')
    expect(icon).toHaveAttribute('aria-hidden', 'true')
  })
})
