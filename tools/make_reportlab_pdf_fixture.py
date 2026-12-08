"""Generate the synthetic form fixture (requires ReportLab)."""
from pathlib import Path

from reportlab.pdfgen.canvas import Canvas

path = Path(__file__).resolve().parents[1] / "tests/Arkki.Tests/Data/Pdf/reportlab-form.pdf"
pdf = Canvas(str(path), pagesize=(200, 200), invariant=True, author="Arkki Tests")
pdf.drawString(20, 170, "Form fixture")
pdf.acroForm.textfield(name="customer", value="Original", x=20, y=140, width=120, height=16)
pdf.acroForm.textfield(name="reference", value="A-123", x=20, y=116, width=120, height=16)
pdf.save()
