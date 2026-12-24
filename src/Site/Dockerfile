# The public site of SIPAT Online (sipatonline.com): the landing page and the checkout. An image of its own, apart from
# the platform's, so that the site changes and ships on its own. It is built here and served as plain files.
# The build runs on the machine that builds, with no emulation for the ARM VM of dev; only the nginx stage is per platform.
FROM --platform=$BUILDPLATFORM node:24-alpine AS build
WORKDIR /site
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npm run build

# nginx itself reads the configuration before it ships: one it refuses stops the build here, and not the site on the VM.
# It runs on the machine that builds too; the image below takes the file from here, so what ships is what was read.
FROM --platform=$BUILDPLATFORM nginx:1.30-alpine AS config
COPY nginx.conf /etc/nginx/conf.d/default.conf
RUN nginx -t

# the same nginx as the platform's web image (deploy/nginx/Dockerfile): on the VM both share its layers
FROM nginx:1.30-alpine
COPY --from=config /etc/nginx/conf.d/default.conf /etc/nginx/conf.d/default.conf
COPY --from=build /site/dist /usr/share/nginx/html
EXPOSE 80
