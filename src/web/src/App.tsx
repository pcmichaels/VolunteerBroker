import { Navigate, Route, Routes } from 'react-router-dom';
import { AppLayout } from './layout/AppLayout';
import { HomePage } from './pages/HomePage';
import { OrganisationHomePage } from './pages/organisation/OrganisationHomePage';
import { RequestOnBehalfPage } from './pages/requests/RequestOnBehalfPage';
import { VolunteerHomePage } from './pages/volunteer/VolunteerHomePage';
import './App.css';

export default function App() {
  return (
    <Routes>
      <Route path="/" element={<AppLayout />}>
        <Route index element={<HomePage />} />
        <Route path="volunteer" element={<VolunteerHomePage />} />
        <Route path="organisation" element={<OrganisationHomePage />} />
        <Route path="requests/on-behalf" element={<RequestOnBehalfPage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  );
}
