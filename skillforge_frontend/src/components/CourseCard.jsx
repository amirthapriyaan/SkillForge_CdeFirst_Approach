import { ArrowUpRight, BookOpen, Clock3, Pencil, Trash2 } from 'lucide-react';
import { Link } from 'react-router-dom';
import { getCoursePalette } from '../utils/format';

const symbols = ['</>', '{ }', '01', 'SQL', 'AI'];

export default function CourseCard({ course, role, currentUserId, onDelete }) {
  const teacher = role === 'Teacher' && Number(course.createdByUserId) === Number(currentUserId);
  const palette = getCoursePalette(course.courseId);
  const symbol = symbols[Math.abs(Number(course.courseId) || 0) % symbols.length];
  return (
    <article className="course-card">
      <div className={`course-cover cover-${palette}`}>
        <div className="cover-topline"><span className="course-code">{course.courseCode}</span><span className={`status-pill status-${String(course.courseStatus || 'Published').toLowerCase()}`}>{course.courseStatus || 'Published'}</span></div>
        <div className="cover-art" aria-hidden="true"><span>{symbol}</span><i /><b /></div>
        <div className="cover-bottom"><span>{course.categoryName || 'Learning path'}</span><BookOpen size={18} /></div>
      </div>
      <div className="course-card-content">
        <div className="course-card-title-row"><h3><Link to={`/courses/${course.courseId}`}>{course.title}</Link></h3></div>
        <p className="course-description">{course.description?.trim() || 'A focused learning path designed to build practical skills and confidence.'}</p>
        <div className="course-meta"><span><Clock3 size={15} />{course.durationHours} hours</span><span><BookOpen size={15} />{course.credits} credits</span><span className="difficulty-dot">{course.difficultyLevel}</span></div>
        <div className="course-card-footer"><Link className="course-open" to={`/courses/${course.courseId}`}>Explore course <ArrowUpRight size={16} /></Link>{teacher && <div className="card-actions"> <Link to={`/courses/${course.courseId}/edit`} aria-label={`Edit ${course.title}`} title="Edit course"><Pencil size={16} /></Link>{onDelete && <button type="button" aria-label={`Delete ${course.title}`} title="Delete course" onClick={() => onDelete(course)}><Trash2 size={16} /></button>}</div>}</div>
      </div>
    </article>
  );
}
