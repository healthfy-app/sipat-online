# The public site of SIPAT Online (sipatonline.com): the landing page and the checkout. An image of its own, apart from
# the platform's, so that the site changes and ships on its own. It is built here and served as plain files.
# The build runs on the machine that builds, with no emulation for the ARM VM of dev; only the nginx stage is per platform.
FROM --platform=$BUILDPLATFORM node:24-alpine AS build
WORKDIR /site
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npm run build

# the same nginx as the platform's web image (deploy/nginx/Dockerfile): on the VM both share its layers
FROM nginx:1.28-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /site/dist /usr/share/nginx/html
EXPOSE 80
