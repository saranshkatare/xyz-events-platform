/** @type {import('tailwindcss').Config} */
export default {
  content: [
    "./index.html",
    "./src/**/*.{js,ts,jsx,tsx}",
  ],
  theme: {
    extend: {
      colors: {
        brand: {
          50: '#F0F6FA',
          100: '#D9E8F3',
          200: '#B0CFE5',
          300: '#7CB2D4',
          400: '#4691BF',
          500: '#2373A5',
          600: '#175C88',
          700: '#0F4C81', // Deep Navy Corporate Accent
          800: '#0B3B66',
          900: '#072A4A',
        },
        status: {
          confirmed: '#15803D',
          published: '#15803D',
          waitlisted: '#B45309',
          draft: '#B45309',
          cancelled: '#B91C1C',
          full: '#B91C1C',
        }
      },
      fontFamily: {
        sans: ['Inter', 'system-ui', '-apple-system', 'sans-serif'],
      },
      borderRadius: {
        'button': '6px',
      }
    },
  },
  plugins: [],
}
