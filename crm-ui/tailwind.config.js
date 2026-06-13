/** @type {import('tailwindcss').Config} */
export default {
  content: ['./index.html', './src/**/*.{js,ts,jsx,tsx}'],
  theme: {
    extend: {
      colors: {
        brand: {
          50:  '#eef2ff',
          100: '#e0e7ff',
          500: '#6366f1',
          600: '#4f46e5',
          700: '#4338ca',
          800: '#3730a3',
          900: '#312e81',
        },
        sidebar: {
          bg:      '#0f172a',
          hover:   '#1e293b',
          active:  '#312e81',
          border:  '#1e293b',
          text:    '#94a3b8',
          heading: '#64748b',
        },
      },
    },
  },
  plugins: [],
}
