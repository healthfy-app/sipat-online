/**
 * How far the server lets each thing go. The portal says it before the trip: the field stops there, and a file too big is
 * refused on the spot. LimitsOnBothSidesTests compares every line with the server's.
 */
export const limits = {
  // people and their access
  personName: 150,
  login: 128,
  registration: 64,
  email: 256,
  shortestPassword: 6,
  longestPassword: 128,
  placeName: 100,
  importRows: 2000,
  signupLinkName: 80,
  rosterLines: 20_000,
  linkPlaces: 20_000,
  linkDays: 366,
  signupDecisions: 100,
  shortestKey: 6,
  longestKey: 20,

  // companies
  companyName: 150,
  companyKey: 63,
  accessDays: 30,
  accessReason: 200,
  companyPeople: 1_000_000,
  contact: 200,
  address: 300,
  logoBytes: 256 * 1024,
  bannerBytes: 1_500_000,
  fewestVideoGigabytes: 1,
  mostVideoGigabytes: 2000,
  standardVideoGigabytes: 20,

  // sales, letters and the companies to call
  saleValue: 9_999_999.99,
  salePeople: 1_000_000,
  saleNote: 300,
  boletoDays: 30,
  letterEmail: 200,
  letterSubject: 150,
  letterText: 4000,
  marketName: 200,
  marketContact: 200,
  marketSource: 500,
  marketSourceUrl: 500,
  marketNote: 500,

  // trainings
  trainingTitle: 200,
  trainingDescription: 2000,
  categoryName: 80,
  videoTitle: 200,
  videoBytes: 2 * 1024 * 1024 * 1024,
  coverBytes: 2 * 1024 * 1024,
  days: 14,
  dayTitle: 160,
  dayVideos: 10,
  dayGames: 5,
  certificateCoverBytes: 1_000_000,
  certificatePictureBytes: 256 * 1024,

  // games, draws and the ranking
  gameTitle: 200,
  gameQuestions: 50,
  gameQuestion: 500,
  gameText: 200,
  gameReason: 300,
  gameImageAddress: 2000,
  gameRisks: 12,
  fewestCards: 3,
  mostCards: 20,
  drawName: 80,
  prizes: 10,
  prizeName: 80,
  rankingPrize: 200,

  // what people write
  chatMessage: 2000,
  helpMessage: 2000,
  helpQuestion: 200,
  helpAnswer: 4000,
  comment: 1000,
  exportRequester: 150,
  exportReason: 300,
  helpPage: 30,
  replyPage: 50,

  // the most lines a list gives at a time
  page: 100,
} as const;
