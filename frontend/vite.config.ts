import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import tailwindcss from '@tailwindcss/vite';
const target=process.env.API_PROXY_TARGET||'http://127.0.0.1:5080';
export default defineConfig({plugins:[react(),tailwindcss()],server:{port:5173,strictPort:true,proxy:{'/api':{target,changeOrigin:false}}},preview:{port:4173,proxy:{'/api':{target,changeOrigin:false}}},build:{outDir:'dist'}});
