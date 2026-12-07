import { defineConfig, presetWind3 } from 'unocss'

export default defineConfig({
  presets: [presetWind3()],
  shortcuts: {
    'nav-link':
      'flex min-w-0 items-center gap-3 rounded-app px-3 py-2.5 text-sm font-semibold text-muted no-underline transition-colors hover:bg-surface hover:text-ink',
    'nav-link-active': 'bg-brand-soft text-brand shadow-sm',
    'page-eyebrow': 'text-xs font-bold uppercase tracking-[0.12em] text-brand sm:text-sm',
    'page-title': 'mt-2 text-2xl font-bold leading-tight text-ink sm:text-3xl',
    'page-description': 'mt-2 max-w-3xl text-sm leading-6 text-muted sm:text-base',
    'surface-card': 'rounded-app border border-line bg-surface shadow-sm',
    'text-link': 'font-semibold text-secondary underline-offset-3 hover:underline',
  },
  theme: {
    colors: {
      brand: 'var(--rzd-red)',
      'brand-hover': 'var(--rzd-dark-red)',
      'brand-soft': 'var(--rzd-red-soft)',
      secondary: 'var(--rzd-blue)',
      'secondary-soft': 'var(--rzd-blue-soft)',
      graphite: 'var(--rzd-graphite)',
      black: 'var(--rzd-black)',
      surface: 'var(--rzd-surface)',
      canvas: 'var(--rzd-canvas)',
      ink: 'var(--rzd-graphite)',
      muted: 'var(--rzd-muted)',
      line: 'var(--rzd-line)',
      danger: 'var(--semantic-danger)',
      success: 'var(--semantic-success)',
      'success-soft': 'var(--semantic-success-soft)',
      warning: 'var(--semantic-warning)',
      'warning-soft': 'var(--semantic-warning-soft)',
      'danger-soft': 'var(--semantic-danger-soft)',
    },
    borderRadius: {
      app: 'var(--app-radius)',
    },
  },
})
