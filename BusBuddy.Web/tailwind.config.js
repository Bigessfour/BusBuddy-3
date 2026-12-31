/** @type {import('tailwindcss').Config} */
module.exports = {
  darkMode: 'class',
  content: ['./Components/**/*.{razor,html,cs}', './wwwroot/**/*.html'],
  theme: {
    extend: {
      colors: {
        primary: {
          600: '#4f46e5',
          700: '#4338ca',
        },
      },
    },
  },
  plugins: [require('@tailwindcss/forms')],
};