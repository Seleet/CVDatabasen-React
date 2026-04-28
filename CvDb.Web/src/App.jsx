import { useMemo, useState } from 'react'
import heroImage from '../cvdbcoll.png'

const apiBaseUrl = import.meta.env.VITE_API_BASE_URL || 'https://app-cvdb-mselin01.azurewebsites.net'

const defaultForm = {
  firstName: '',
  lastName: '',
  email: '',
  phone: '',
  skills: '',
}

function App() {
  const [form, setForm] = useState(defaultForm)
  const [cvFile, setCvFile] = useState(null)
  const [uploadMessage, setUploadMessage] = useState('')
  const [uploadError, setUploadError] = useState('')
  const [isUploading, setIsUploading] = useState(false)

  const [searchSkills, setSearchSkills] = useState('')
  const [searchResults, setSearchResults] = useState([])
  const [searchError, setSearchError] = useState('')
  const [isSearching, setIsSearching] = useState(false)

  const hasResults = useMemo(() => searchResults.length > 0, [searchResults])

  function updateField(key, value) {
    setForm((current) => ({ ...current, [key]: value }))
  }

  function toApiUrl(path) {
    return `${apiBaseUrl}${path}`
  }

  function toFileUrl(fileUrl) {
    if (!fileUrl) {
      return '#'
    }

    if (fileUrl.startsWith('http://') || fileUrl.startsWith('https://')) {
      return fileUrl
    }

    return `${apiBaseUrl}${fileUrl}`
  }

  async function handleUpload(event) {
    event.preventDefault()
    setUploadError('')
    setUploadMessage('')

    if (!cvFile) {
      setUploadError('Välj en CV-fil innan du laddar upp.')
      return
    }

    setIsUploading(true)

    try {
      const payload = new FormData()
      payload.append('FirstName', form.firstName)
      payload.append('LastName', form.lastName)
      payload.append('Email', form.email)
      payload.append('Phone', form.phone)
      payload.append('Skills', form.skills)
      payload.append('CvFile', cvFile)

      const response = await fetch(toApiUrl('/api/cv/upload'), {
        method: 'POST',
        body: payload,
      })

      const body = await response.json()
      if (!response.ok) {
        throw new Error(body.error || 'Uppladdning misslyckades.')
      }

      setUploadMessage(`CV uppladdat. Kandidat-id: ${body.id}`)
      setForm(defaultForm)
      setCvFile(null)
    } catch (error) {
      setUploadError(error.message || 'Något gick fel vid uppladdning.')
    } finally {
      setIsUploading(false)
    }
  }

  async function handleSearch(event) {
    event.preventDefault()
    setSearchError('')
    setSearchResults([])

    if (!searchSkills.trim()) {
      setSearchError('Ange minst en skill, t.ex. azure,c#.')
      return
    }

    setIsSearching(true)
    try {
      const query = encodeURIComponent(searchSkills)
      const response = await fetch(toApiUrl(`/api/cv/search?skills=${query}`))
      const body = await response.json()

      if (!response.ok) {
        throw new Error(body.error || 'Sökning misslyckades.')
      }

      setSearchResults(body)
    } catch (error) {
      setSearchError(error.message || 'Något gick fel vid sökning.')
    } finally {
      setIsSearching(false)
    }
  }

  return (
    <main className="page">
      <header className="hero">
        <img className="hero-image" src={heroImage} alt="Glada kollegor som samarbetar" />
      </header>

      <section className="card">
        <h2>/upload</h2>
        <form onSubmit={handleUpload} className="form-grid">
          <label>
            Förnamn
            <input
              required
              value={form.firstName}
              onChange={(e) => updateField('firstName', e.target.value)}
            />
          </label>
          <label>
            Efternamn
            <input
              required
              value={form.lastName}
              onChange={(e) => updateField('lastName', e.target.value)}
            />
          </label>
          <label>
            E-post
            <input
              required
              type="email"
              value={form.email}
              onChange={(e) => updateField('email', e.target.value)}
            />
          </label>
          <label>
            Telefon
            <input
              required
              value={form.phone}
              onChange={(e) => updateField('phone', e.target.value)}
            />
          </label>
          <label className="full">
            Skills (kommaseparerat)
            <input
              required
              placeholder="azure,c#,react"
              value={form.skills}
              onChange={(e) => updateField('skills', e.target.value)}
            />
          </label>
          <label className="full">
            CV-fil
            <input
              required
              type="file"
              onChange={(e) => setCvFile(e.target.files?.[0] || null)}
            />
          </label>
          <button type="submit" disabled={isUploading} className="full">
            {isUploading ? 'Laddar upp...' : 'Ladda upp CV'}
          </button>
        </form>
        {uploadMessage ? <p className="ok">{uploadMessage}</p> : null}
        {uploadError ? <p className="error">{uploadError}</p> : null}
      </section>

      <section className="card">
        <h2>/search</h2>
        <form onSubmit={handleSearch} className="search-row">
          <input
            placeholder="t.ex. azure,c#"
            value={searchSkills}
            onChange={(e) => setSearchSkills(e.target.value)}
          />
          <button type="submit" disabled={isSearching}>
            {isSearching ? 'Söker...' : 'Sök'}
          </button>
        </form>

        {searchError ? <p className="error">{searchError}</p> : null}

        {hasResults ? (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Id</th>
                  <th>Namn</th>
                  <th>E-post</th>
                  <th>Telefon</th>
                  <th>Skills</th>
                  <th>CV</th>
                </tr>
              </thead>
              <tbody>
                {searchResults.map((candidate) => (
                  <tr key={candidate.id}>
                    <td>{candidate.id}</td>
                    <td>{candidate.firstName} {candidate.lastName}</td>
                    <td>{candidate.email}</td>
                    <td>{candidate.phone}</td>
                    <td>{candidate.skills}</td>
                    <td>
                      <a href={toFileUrl(candidate.fileUrl)} target="_blank" rel="noreferrer">
                        {candidate.originalFileName}
                      </a>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : (
          <p>Inga resultat ännu. Gör en sökning för att visa kandidater.</p>
        )}
      </section>
    </main>
  )
}

export default App
