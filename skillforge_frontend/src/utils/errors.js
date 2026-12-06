const FIELD_LABELS = {
  FullName: 'full name', DateOfBirth: 'date of birth', Email: 'email address',
  Password: 'password', CourseCode: 'course code', Title: 'course title',
  Description: 'description', CategoryId: 'category', Credits: 'credits',
  DurationHours: 'course duration', DifficultyLevel: 'difficulty level',
  Department: 'department', HighestQualification: 'qualification',
  Specialization: 'specialization', YearsOfExperience: 'years of experience',
};

function validationMessage(data) {
  if (!data?.errors || typeof data.errors !== 'object') return null;
  const fields = Object.keys(data.errors).map((key) => {
    const part = key.split('.').pop();
    const normalized = part ? part[0].toUpperCase() + part.slice(1) : '';
    return FIELD_LABELS[normalized];
  }).filter(Boolean);
  if (!fields.length) return 'Some information needs your attention. Review the highlighted fields and try again.';
  if (fields.length === 1) return `Please check the ${fields[0]} and try again.`;
  return `Please check these fields and try again: ${fields.join(', ')}.`;
}

export function getApiError(error, fallback = 'We could not complete that request. Please try again.') {
  const response = error?.response;
  const status = response?.status;
  const data = response?.data;
  const validation = validationMessage(data);
  if (validation) return validation;

  const title = String(data?.title || '').toLowerCase();
  const code = data?.code || data?.Code;
  if (title.includes('skillforge student email')) return 'Use your SkillForge student email in the format name.student@skillforge.edu.com.';
  if (title.includes('skillforge teacher email')) return 'Use your SkillForge teacher email in the format name.teacher@skillforge.edu.com.';
  if (title.includes('incomplete teacher application')) return 'Complete your department, qualification, specialization and years of experience.';
  if (title.includes('invalid credentials')) return 'The email address or password is incorrect. Check your details and try again.';
  if (title.includes('approval pending') || title.includes('teacher approval required')) return 'Your teacher application is awaiting review. You can sign in after it is approved.';
  if (title.includes('account unavailable')) return 'This account is not currently active. Please contact your administrator for help.';
  if (code === 'EMAIL_ALREADY_REGISTERED') return 'An account with this email already exists. Try signing in instead.';
  if (code === 'COURSE_CODE_ALREADY_EXISTS') return 'That course code is already in use. Choose a different code.';

  if (!response) {
    if (error?.code === 'ECONNABORTED' || error?.code === 'ETIMEDOUT') return 'The request took too long. Check your connection and try again.';
    return 'We cannot connect to SkillForge right now. Check that the service is running and try again.';
  }
  const messages = {
    400: 'Some information is missing or needs correction. Review the form and try again.',
    401: 'Your session has expired. Please sign in again.',
    403: 'You do not have permission to do that.',
    404: 'We could not find the requested page or course. It may no longer be available.',
    409: 'This change conflicts with an existing record. Refresh the page and try again.',
    413: 'The information submitted is too large. Shorten it and try again.',
    429: 'You have made several requests in a short time. Wait a moment and try again.',
    500: 'SkillForge is having a temporary problem. Please try again shortly.',
    502: 'SkillForge is temporarily unavailable. Please try again shortly.',
    503: 'SkillForge is temporarily unavailable. Please try again shortly.',
    504: 'The service took too long to respond. Please try again.',
  };
  return messages[status] || fallback;
}
