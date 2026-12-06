import { useEffect, useState } from 'react';
import { ArrowLeft, BookOpen, Clock3, Pencil, Tag } from 'lucide-react';
import { Link, useParams } from 'react-router-dom';
import { courseApi } from '../api/courseApi';
import { useAuth } from '../auth/AuthContext';
import { getApiError } from '../utils/errors';
import { getCoursePalette, formatDate } from '../utils/format';
import { ErrorState, PageLoader } from '../components/Feedback';

export default function CourseDetails() {
  const { id } = useParams(); const { role, user } = useAuth();
  const [course, setCourse] = useState(null); const [loading, setLoading] = useState(true); const [error, setError] = useState(''); const [reload, setReload] = useState(0);
  useEffect(() => { let live = true; setLoading(true); courseApi.get(id).then((data) => { if (live) setCourse(data); }).catch((err) => { if (live) setError(getApiError(err)); }).finally(() => { if (live) setLoading(false); }); return () => { live = false; }; }, [id, reload]);
  if (loading) return <PageLoader label="Opening course details…" />;
  if (error || !course) return <ErrorState message={error || 'This course is no longer available.'} onRetry={() => setReload((value) => value + 1)} />;
  return <div className="page-stack"><Link to="/courses" className="back-link"><ArrowLeft size={16} /> Back to courses</Link><section className={`detail-hero cover-${getCoursePalette(course.courseId)}`}><div className="detail-hero-copy"><span className="course-code">{course.courseCode}</span><span className={`status-pill status-${String(course.courseStatus).toLowerCase()}`}>{course.courseStatus}</span><h1>{course.title}</h1><p>{course.categoryName}</p></div><div className="detail-hero-art" aria-hidden="true"><BookOpen size={88} strokeWidth={1.1} /></div></section><div className="detail-layout"><article className="detail-main panel"><div className="eyebrow">ABOUT THIS COURSE</div><h2>What you’ll learn</h2><p className="detail-description">{course.description || 'This course is designed to help you develop practical knowledge through a structured learning path.'}</p><div className="detail-meta-grid"><DetailMeta icon={Clock3} label="Duration" value={`${course.durationHours} hours`} /><DetailMeta icon={BookOpen} label="Credits" value={course.credits} /><DetailMeta icon={Tag} label="Difficulty" value={course.difficultyLevel} /></div></article><aside className="detail-aside panel"><div className="eyebrow">COURSE SUMMARY</div><h3>Course information</h3><Info label="Course code" value={course.courseCode} /><Info label="Subject area" value={course.categoryName} /><Info label="Created" value={formatDate(course.createdAt)} /><Info label="Last updated" value={formatDate(course.updatedAt)} /><Info label="Published" value={formatDate(course.publishedAt)} />{role === 'Teacher' && Number(course.createdByUserId) === Number(user?.userId) && <Link className="button button-primary button-full" to={`/courses/${course.courseId}/edit`}><Pencil size={16} /> Edit course</Link>}</aside></div></div>;
}
function DetailMeta({ icon: Icon, label, value }) { return <div className="detail-meta"><span><Icon size={18} /></span><div><small>{label}</small><strong>{value}</strong></div></div>; }
function Info({ label, value }) { return <div className="info-row"><span>{label}</span><strong>{value || '—'}</strong></div>; }
