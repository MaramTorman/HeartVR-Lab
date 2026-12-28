// Repository pattern: the only code that queries the database
exports.userRepository = (db) => ({
  findByEmail: (email) => db.user.findUnique({ where: { email } }),
  create: (data) => db.user.create({ data }),
});

exports.heartPartRepository = (db) => ({
  findAll: () => db.heartPart.findMany({ orderBy: { displayOrder: 'asc' } }),
  findById: (id) => db.heartPart.findUnique({ where: { id } }),
  create: (data) => db.heartPart.create({ data }),
  update: (id, data) => db.heartPart.update({ where: { id }, data }),
  remove: (id) => db.heartPart.delete({ where: { id } }),
});
