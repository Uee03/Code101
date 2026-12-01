#include <iostream>
#include <mutex>
#include <string>
#include <vector>

using namespace std;  // REVIEW 1: a using-directive that pulls the whole standard library into scope

// Goal: review this program as you would review a pull request. It compiles and prints a result, but every
// line marked REVIEW breaks a guideline of this level. Fix them all; the printed answer may change where
// the old answer was wrong (the TODO at the end tells you which one).

mutex m;
int counter = 0;  // REVIEW 2: a mutable global

struct Report {
    string* title;  // REVIEW 3: an owning raw pointer
    vector<int> values;
};

Report* make_report(const string& title) {  // REVIEW 4: returns an owning raw pointer
    Report* report = new Report;
    report->title = new string(title);
    return report;
}

void add_value(Report* report, int value) {
    m.lock();  // REVIEW 5: manual lock and unlock
    report->values.push_back(value);
    counter++;
    m.unlock();
}

int average(vector<int> values) {  // REVIEW 6: copies the vector; integer division drops the fraction
    int sum = 0;
    for (int i = 0; i < (int)values.size(); i++) {  // REVIEW 7: C-style cast and a signed index
        sum += values[i];
    }
    return values.size() == 0 ? 0 : sum / (int)values.size();
}

int main() {
    Report* report = make_report("totals");
    add_value(report, 10);
    add_value(report, 20);
    add_value(report, 31);
    cout << *report->title << ": " << average(report->values) << " (" << counter << " values)" << endl;  // REVIEW 8: endl flushes every time
    delete report->title;
    delete report;
    // TODO: after your fixes the average should be printed as a floating-point number (20.3333).
    return 0;
}
