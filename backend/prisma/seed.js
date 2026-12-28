const { PrismaClient } = require('@prisma/client');
const bcrypt = require('bcryptjs');
const db = new PrismaClient();

// [code, name, type, location, function]
const parts = [
  ['RA', 'Right atrium', 'chamber', 'Upper right side', 'Receives oxygen-poor blood from the body.'],
  ['RV', 'Right ventricle', 'chamber', 'Lower right side', 'Pumps blood to the lungs.'],
  ['LA', 'Left atrium', 'chamber', 'Upper left side', 'Receives oxygen-rich blood from the lungs.'],
  ['LV', 'Left ventricle', 'chamber', 'Lower left side', 'Pumps blood to the body.'],
  [
    'TRI',
    'Tricuspid valve',
    'valve',
    'Between right atrium and right ventricle',
    'Stops backflow into the right atrium.',
  ],
  ['PUL', 'Pulmonary valve', 'valve', 'Exit of the right ventricle', 'Stops backflow from the pulmonary artery.'],
  ['MIT', 'Mitral valve', 'valve', 'Between left atrium and left ventricle', 'Stops backflow into the left atrium.'],
  ['AOR', 'Aortic valve', 'valve', 'Exit of the left ventricle', 'Stops backflow from the aorta.'],
];

async function main() {
  const { ADMIN_EMAIL: email, ADMIN_PASSWORD: password } = process.env;
  if (!email || !password) throw new Error('Set ADMIN_EMAIL and ADMIN_PASSWORD');
  await db.user.upsert({
    where: { email: email.toLowerCase() },
    update: {},
    create: {
      username: 'Admin',
      email: email.toLowerCase(),
      passwordHash: await bcrypt.hash(password, 10),
      role: 'ADMIN',
    },
  });
  if (await db.heartPart.count()) return;
  await db.heartPart.createMany({
    data: parts.map(([modelReference, name, partType, description, fn], i) => ({
      name,
      partType,
      description,
      function: fn,
      modelReference,
      displayOrder: i + 1,
    })),
  });
}
main().finally(() => db.$disconnect());
