// the chat asks the server for its own state on every page; these tests count and order the portal's own calls

/** What stands for `./chat/ChatWidget` in these tests. */
export const chatWidget = () => ({ ChatWidget: () => null });

/** What stands for `./comments/CommentsBadge` in these tests. */
export const commentsBadge = () => ({ CommentsBadge: () => null, commentsChanged: 'sipat:comments-changed' });

/** What stands for `./chat/help/SupportBadge` in these tests. */
export const supportBadge = () => ({ SupportBadge: () => null, supportChanged: 'sipat:support-changed' });

/** What stands for `./signup/SignupBadge` in these tests. */
export const signupBadge = () => ({ SignupBadge: () => null });

/** What stands for `./entries/EntriesBadge` in these tests. */
export const entriesBadge = () => ({ EntriesBadge: () => null });

/** What stands for `./signup/SignupWay` in these tests. */
export const signupWay = () => ({ SignupWay: () => null });
