-- Enche a demonstração (docker-local.ps1 seed) até o tamanho de uma empresa grande: 5.000 pessoas em Microsoft, 150 em
-- cada uma das outras, com progresso, jogos, chat, comentários, curtidas e certificados. Só dados inventados.
-- Roda uma vez, num banco descartável, logo depois do --initialize-database.
\set ON_ERROR_STOP on
SET synchronous_commit = off;

UPDATE tenancy."Tenants" SET "Plan" = 3, "ChatEnabled" = true, "DrawEnabled" = true, "MaxPeople" = NULL WHERE "Key" LIKE '%-demo';

CREATE TEMP TABLE b_company AS
SELECT "Id" AS tenant, CASE WHEN "Key" = 'microsoft-demo' THEN 5000 ELSE 150 END AS people, "Key" = 'microsoft-demo' AS big
FROM tenancy."Tenants" WHERE "Key" LIKE '%-demo';

-- as opções 2 e 3 da demonstração não foram entregues a ninguém, e o início daria a todos o que falta: saem
CREATE TEMP TABLE b_unused AS SELECT "Id" AS track FROM learning."LearningTracks" t
WHERE NOT EXISTS (SELECT 1 FROM learning."LearningAssignments" a WHERE a."TrackId" = t."Id" AND a."RevokedAt" IS NULL);
DELETE FROM learning."LearningContentSnapshots" s USING learning."LearningTrackRevisions" r, b_unused WHERE r."TrackId" = track AND s."RevisionId" = r."Id";
DELETE FROM learning."LearningLessons" USING b_unused WHERE "TrackId" = track;
DELETE FROM learning."LearningAssignments" USING b_unused WHERE "TrackId" = track;
DELETE FROM learning."LearningTrackRevisions" USING b_unused WHERE "TrackId" = track;
DELETE FROM learning."LearningTracks" USING b_unused WHERE "Id" = track;

INSERT INTO identity."CompanyUnits" ("Id", "TenantId", "Name", "NameKey", "IsActive", "CreatedAt", "ChatDisabled")
SELECT md5(tenant || 'unidade' || n)::uuid, tenant, 'Unidade ' || n, 'UNIDADE ' || n, true, now(), false
FROM b_company, generate_series(1, 12) n;
INSERT INTO identity."CompanySectors" ("Id", "TenantId", "Name", "NameKey", "IsActive", "CreatedAt")
SELECT md5(tenant || 'setor' || n)::uuid, tenant, 'Setor ' || n, 'SETOR ' || n, true, now()
FROM b_company, generate_series(1, 15) n;
INSERT INTO identity."CompanyUnitSectors" ("UnitId", "SectorId", "TenantId")
SELECT md5(tenant || 'unidade' || u)::uuid, md5(tenant || 'setor' || s)::uuid, tenant
FROM b_company, generate_series(1, 12) u, generate_series(1, 15) s;

-- 240 vídeos na biblioteca, de 5 minutos, e um diferente em cada aula da empresa
INSERT INTO learning."PlatformCourseVideos"
SELECT (jsonb_populate_record(v, jsonb_build_object('Id', md5('video' || n)::uuid, 'Title', 'Segurança no trabalho em altura, parte ' || n,
    'DurationMilliseconds', 300000, 'HasSd480', true, 'HasFhd1080', true, 'CreatedAt', now() - n * interval '1 hour'))).*
FROM learning."PlatformCourseVideos" v, generate_series(1, 240) n WHERE v."Id" = 'c5000000-0000-4000-8000-000000000001';

-- a empresa grande tem quatro treinamentos: a SIPAT, o de incêndio e duas cópias da SIPAT
CREATE TEMP TABLE b_copy AS
SELECT e."Id" AS event, e."CourseId" AS course, e."TenantId" AS tenant, k
FROM sipats."SipatEvents" e JOIN b_company c ON c.tenant = e."TenantId" AND c.big, generate_series(1, 2) k
WHERE e."Title" LIKE 'SIPAT de demonstra%';
INSERT INTO learning."PlatformCourses"
SELECT (jsonb_populate_record(p, jsonb_build_object('Id', md5(p."Id"::text || k)::uuid, 'Title', p."Title" || ' ' || k))).*
FROM learning."PlatformCourses" p JOIN b_copy ON b_copy.course = p."Id";
INSERT INTO sipats."SipatEvents"
SELECT (jsonb_populate_record(e, jsonb_build_object('Id', md5(e."Id"::text || k)::uuid, 'CourseId', md5(e."CourseId"::text || k)::uuid,
    'Title', e."Title" || ' ' || k))).*
FROM sipats."SipatEvents" e JOIN b_copy ON b_copy.event = e."Id";
CREATE TEMP TABLE b_track AS
SELECT t."Id" AS track, t."CurrentRevisionId" AS revision, k FROM learning."LearningTracks" t JOIN b_copy ON b_copy.event = t."SipatEventId";
INSERT INTO learning."LearningTracks"
SELECT (jsonb_populate_record(t, jsonb_build_object('Id', md5(t."Id"::text || k)::uuid, 'SipatEventId', md5(t."SipatEventId"::text || k)::uuid,
    'CurrentRevisionId', md5(t."CurrentRevisionId"::text || k)::uuid))).*
FROM learning."LearningTracks" t JOIN b_track ON b_track.track = t."Id";
INSERT INTO learning."LearningTrackRevisions"
SELECT (jsonb_populate_record(r, jsonb_build_object('Id', md5(r."Id"::text || k)::uuid, 'TrackId', md5(r."TrackId"::text || k)::uuid))).*
FROM learning."LearningTrackRevisions" r JOIN b_track ON b_track.revision = r."Id";
INSERT INTO learning."LearningLessons"
SELECT (jsonb_populate_record(l, jsonb_build_object('Id', md5(l."Id"::text || k)::uuid, 'TrackId', md5(l."TrackId"::text || k)::uuid,
    'RevisionId', md5(l."RevisionId"::text || k)::uuid))).*
FROM learning."LearningLessons" l JOIN b_track ON b_track.revision = l."RevisionId";
INSERT INTO learning."LearningContentSnapshots"
SELECT (jsonb_populate_record(s, jsonb_build_object('RevisionId', md5(s."RevisionId"::text || k)::uuid))).*
FROM learning."LearningContentSnapshots" s JOIN b_track ON b_track.revision = s."RevisionId";
INSERT INTO learning."LearningAssignments"
SELECT (jsonb_populate_record(a, jsonb_build_object('Id', gen_random_uuid(), 'TrackId', md5(a."TrackId"::text || k)::uuid))).*
FROM learning."LearningAssignments" a JOIN b_track ON b_track.track = a."TrackId";

CREATE TEMP TABLE b_lesson AS
SELECT l."Id" AS id, l."TenantId" AS tenant, l."TrackId" AS track, l."RevisionId" AS revision, t."SipatEventId" AS event,
       row_number() OVER (PARTITION BY l."TenantId" ORDER BY t."SipatEventId", t."DayPosition", l."Position", l."Id") AS place,
       row_number() OVER (PARTITION BY t."SipatEventId" ORDER BY t."DayPosition", l."Position", l."Id") AS rank,
       count(*) OVER (PARTITION BY t."SipatEventId") AS total
FROM learning."LearningLessons" l JOIN learning."LearningTracks" t ON t."CurrentRevisionId" = l."RevisionId"
WHERE EXISTS (SELECT 1 FROM learning."LearningAssignments" a WHERE a."TrackId" = t."Id" AND a."RevokedAt" IS NULL);
UPDATE learning."LearningLessons" l
SET "ProviderAssetReference" = 'catalog:' || md5('video' || (1 + b.place % 240))::uuid, "DurationMilliseconds" = 300000
FROM b_lesson b WHERE b.id = l."Id";

-- as pessoas: a mesma senha de maria.jose
CREATE TEMP TABLE b_person AS
SELECT md5(tenant || 'pessoa' || n)::uuid AS id, tenant, big, n,
       md5(tenant || 'unidade' || (1 + n % 12))::uuid AS unit, md5(tenant || 'setor' || (1 + n % 15))::uuid AS sector,
       CASE WHEN n % 12 = 0 THEN 0 WHEN n % 3 = 0 THEN 1 ELSE (n * 37 % 100) / 100.0 END AS reach
FROM b_company, LATERAL generate_series(1, people) n;
INSERT INTO identity."Users"
SELECT (jsonb_populate_record(u, jsonb_build_object('Id', p.id,
    'UserName', 'account-' || replace(p.id::text, '-', ''), 'NormalizedUserName', upper('account-' || replace(p.id::text, '-', '')),
    'EmployeeIdentifier', 'pessoa' || p.n, 'NormalizedEmployeeIdentifier', 'PESSOA' || p.n,
    'DisplayName', (ARRAY['Ana','Bruno','Carla','Diego','Elisa','Fábio','Gilda','Hugo','Irene','João'])[1 + p.n % 10] || ' ' ||
        (ARRAY['Souza','Oliveira','Pereira','Conceição','Nascimento','Albuquerque','Santos'])[1 + p.n % 7] || ' ' || p.n,
    'UnitId', p.unit, 'SectorId', p.sector, 'SecurityStamp', md5(p.id::text), 'ConcurrencyStamp', gen_random_uuid()))).*
FROM b_person p JOIN identity."Users" u ON u."TenantId" = p.tenant AND u."NormalizedEmployeeIdentifier" = 'MARIA.JOSE';
INSERT INTO identity."AspNetUserRoles" ("UserId", "RoleId")
SELECT p.id, r."RoleId" FROM b_person p JOIN identity."Users" u ON u."TenantId" = p.tenant AND u."NormalizedEmployeeIdentifier" = 'MARIA.JOSE'
JOIN identity."AspNetUserRoles" r ON r."UserId" = u."Id";
INSERT INTO identity."UserAvatars" ("UserId", "TenantId", "Look", "UpdatedAt")
SELECT id, tenant, (ARRAY['homem-fabrica-03-moreno','mulher-escritorio-02-claro-moreno','homem-crespo-fabrica-05-retinto'])[1 + n % 3], now()
FROM b_person WHERE n % 2 = 0;

INSERT INTO learning."LearningAssignments" ("Id", "AssignedAt", "ParticipantId", "TenantId", "TrackId")
SELECT gen_random_uuid(), now() - interval '10 days', p.id, p.tenant, a."TrackId"
FROM b_person p JOIN (SELECT DISTINCT "TenantId", "TrackId" FROM learning."LearningAssignments" WHERE "RevokedAt" IS NULL) a ON a."TenantId" = p.tenant;

INSERT INTO learning."LearningProgress" ("Id", "CompletedAt", "CompletionThresholdPercent", "DurationMilliseconds", "FirstStartedAt",
    "LastAccessedAt", "LastPlaybackPositionMilliseconds", "LessonId", "ParticipantId", "RevisionId", "TenantId", "TrackId", "WatchedRangesJson")
SELECT gen_random_uuid(), CASE WHEN l.rank <= p.reach * l.total THEN now() - (l.total - l.rank) * interval '90 minutes' END, 90, 300000,
    now() - interval '9 days', now() - (l.total - l.rank) * interval '90 minutes', CASE WHEN l.rank <= p.reach * l.total THEN 300000 ELSE 60000 END,
    l.id, p.id, l.revision, p.tenant, l.track,
    CASE WHEN l.rank <= p.reach * l.total THEN '[{"StartMilliseconds":0,"EndMilliseconds":300000}]' ELSE '[{"StartMilliseconds":0,"EndMilliseconds":60000}]' END
FROM b_person p JOIN b_lesson l ON l.tenant = p.tenant AND p.reach > 0 AND l.rank <= p.reach * l.total + 1;

-- 215 jogos na biblioteca, todos valendo para o ranking; os da demonstração são os que as pessoas jogam
INSERT INTO learning."GameModules"
SELECT (jsonb_populate_record(g.game, jsonb_build_object('Id', md5('jogo' || n)::uuid, 'Title', 'Jogo ' || n, 'CreatedAt', now() - n * interval '1 hour'))).*
FROM generate_series(1, 215) n JOIN (SELECT m AS game, row_number() OVER (ORDER BY m."Id") - 1 AS turn, count(*) OVER () AS total
    FROM learning."GameModules" m WHERE m."TenantId" IS NULL) g ON g.turn = n % g.total;
UPDATE learning."GameModules" SET "CountsForRanking" = true;
INSERT INTO learning."LearningActivityOutcomes" ("TenantId", "ParticipantId", "RevisionId", "ActivityId", "GameModuleId", "Outcome", "RecordedAt", "Score", "Stars", "Liked")
SELECT p.tenant, p.id, s."RevisionId", 'placement-' || (game.place - 1), (game.item->>'moduleId')::uuid, 'completed',
       now() - (p.n % 200) * interval '1 hour', 20 + (p.n * 13 + game.place * 7) % 80, 1 + (p.n + game.place)::int % 3, true
FROM learning."LearningContentSnapshots" s
JOIN learning."LearningTracks" t ON t."CurrentRevisionId" = s."RevisionId"
CROSS JOIN LATERAL jsonb_array_elements(s."ContentJson"::jsonb->'placements') WITH ORDINALITY AS game(item, place)
JOIN b_person p ON p.tenant = s."TenantId" AND p.reach > 0.1 AND (p.n + game.place) % 4 <> 0;
INSERT INTO learning."GameQuestionAnswers" ("TenantId", "ParticipantId", "GameModuleId", "QuestionIndex", "AnsweredAt", "Chosen", "Correct")
SELECT DISTINCT o."TenantId", o."ParticipantId", o."GameModuleId", q, o."RecordedAt", q % 4, q % 3 <> 0
FROM learning."LearningActivityOutcomes" o, generate_series(0, 2) q ON CONFLICT DO NOTHING;

INSERT INTO chat."Acceptances" ("UserId", "TenantId", "Version", "AcceptedAt") SELECT id, tenant, 2, now() - interval '9 days' FROM b_person;
INSERT INTO chat."Messages" ("TenantId", "UnitId", "AuthorId", "FromOperation", "Body", "SentAt")
SELECT p.tenant, CASE WHEN m % 2 = 0 THEN p.unit END, p.id, false, 'Pessoal, terminei os vídeos de hoje. O da escada é muito bom, vale para a obra. ' || m,
       now() - (20000 - m) * interval '30 seconds'
FROM generate_series(1, 20000) m JOIN b_person p ON p.big AND p.n = 1 + m * 7 % 5000 ORDER BY m;

INSERT INTO comments."Comments" ("TenantId", "SipatEventId", "VideoReference", "VideoTitle", "AuthorId", "FromOperation", "FromCompany", "Body", "SentAt")
SELECT p.tenant, l.event, lesson."ProviderAssetReference", 'Vídeo da aula', p.id, false, false,
       'Gostei, já vi acontecer parecido no galpão' || CASE WHEN m % 5 = 0 THEN '. Tem material para levar?' ELSE '.' END, now() - (12000 - m) * interval '1 minute'
FROM generate_series(1, 12000) m JOIN b_person p ON p.big AND p.n = 1 + m * 11 % 5000
JOIN b_lesson l ON l.tenant = p.tenant AND l.place = 1 + (m * m) % 40 JOIN learning."LearningLessons" lesson ON lesson."Id" = l.id ORDER BY m;
INSERT INTO comments."Comments" ("TenantId", "SipatEventId", "VideoReference", "VideoTitle", "ParentId", "AuthorId", "FromOperation", "FromCompany", "Body", "SentAt")
SELECT c."TenantId", c."SipatEventId", c."VideoReference", c."VideoTitle", c."Id", p.id, false, false, 'Aqui também.', c."SentAt" + interval '10 minutes'
FROM comments."Comments" c JOIN b_person p ON p.big AND p.n = 1 + c."Id" * 3 % 5000 WHERE c."Id" % 3 = 0;
INSERT INTO comments."VideoLikes" ("TenantId", "SipatEventId", "VideoReference", "UserId", "LikedAt")
SELECT p.tenant, l.event, lesson."ProviderAssetReference", p.id, now() - (p.n % 200) * interval '1 hour'
FROM b_person p JOIN b_lesson l ON l.tenant = p.tenant AND l.rank <= p.reach * l.total AND (p.n + l.place) % 5 = 0
JOIN learning."LearningLessons" lesson ON lesson."Id" = l.id ON CONFLICT DO NOTHING;

-- quem concluiu já tem o certificado guardado, para o emissor não trabalhar durante a medição
-- e no lugar certo (CertificateArchivePath.cs): fora dele a API desenha o PDF de cada um outra vez
CREATE FUNCTION pg_temp.slug(name text) RETURNS text LANGUAGE sql IMMUTABLE AS $$
  SELECT trim(both '-' from left(ltrim(regexp_replace(lower(regexp_replace(normalize(name, NFD), '[\u0300-\u036f]', '', 'g')), '[^a-z0-9]+', '-', 'g'), '-'), 60)) $$;
INSERT INTO learning."ParticipationCertificates" ("Id", "ArchiveKey", "EventTitle", "IsDemonstration", "IssuedAt", "ParticipantId", "SipatEventId", "TenantId", "SnapshotJson")
SELECT c.id, (SELECT concat_ws('/', 'certificados', pg_temp.slug(t."Key"), pg_temp.slug(unit."Name"), pg_temp.slug(sector."Name"),
                  pg_temp.slug(u."DisplayName") || '-' || pg_temp.slug(u."EmployeeIdentifier"), to_char(now() AT TIME ZONE 'UTC', 'YYYY-MM-DD'),
                  pg_temp.slug(c.title) || '-' || left(replace(c.id::text, '-', ''), 8) || '.pdf')
              FROM identity."Users" u JOIN tenancy."Tenants" t ON t."Id" = u."TenantId"
              JOIN identity."CompanyUnits" unit ON unit."Id" = u."UnitId" JOIN identity."CompanySectors" sector ON sector."Id" = u."SectorId"
              WHERE u."Id" = c.person), c.title, false, now(), c.person, c.event, c.tenant, jsonb_build_object('id', c.id, 'tenantId', c.tenant,
    'participantId', c.person, 'sipatEventId', c.event, 'participantName', 'Pessoa', 'companyName', 'Empresa', 'eventTitle', c.title,
    'startsAt', now() - interval '10 days', 'endsAt', now(), 'durationMilliseconds', 3600000, 'issuedAt', now(), 'isDemonstration', false,
    'completionBasis', 'Vídeos assistidos', 'courses', jsonb_build_array('Ergonomia', 'Higiene mental'))::text
FROM (SELECT md5(p.id::text || e."Id")::uuid AS id, p.id AS person, p.tenant, e."Id" AS event, e."Title" AS title
      FROM b_person p JOIN sipats."SipatEvents" e ON e."TenantId" = p.tenant WHERE p.reach = 1) c;

ANALYZE;
SELECT (SELECT count(*) FROM identity."Users") AS pessoas, (SELECT count(*) FROM learning."LearningAssignments") AS dias_entregues,
       (SELECT count(*) FROM learning."LearningProgress") AS progressos, (SELECT count(*) FROM learning."LearningActivityOutcomes") AS jogos_feitos,
       (SELECT count(*) FROM comments."VideoLikes") AS curtidas, (SELECT count(*) FROM learning."ParticipationCertificates") AS certificados,
       pg_size_pretty(pg_database_size(current_database())) AS banco;
